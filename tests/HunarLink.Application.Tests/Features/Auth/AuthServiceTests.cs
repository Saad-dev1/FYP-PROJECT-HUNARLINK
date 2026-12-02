using FluentAssertions;
using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Auth.DTOs;
using HunarLink.Application.Features.Auth.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Auth;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepository = new();
    private readonly Mock<IWalletRepository> _walletRepository = new();
    private readonly Mock<IPasswordHasher> _passwordHasher = new();
    private readonly Mock<IJwtTokenGenerator> _jwtTokenGenerator = new();
    private readonly Mock<ILogger<AuthService>> _logger = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _sut = new AuthService(_userRepository.Object, _walletRepository.Object, _passwordHasher.Object, _jwtTokenGenerator.Object, _logger.Object);
    }

    private static User ActiveVerifiedUser(UserRole role = UserRole.Member) => new()
    {
        Id = Guid.NewGuid(),
        FullName = "Ayesha Khan",
        Email = "ayesha@example.com",
        PasswordHash = "hashed",
        Role = role,
        IsActive = true,
        IsEmailVerified = true
    };

    [Fact]
    public async Task LoginAsync_WithValidCredentials_ReturnsTokenAndUserInfo()
    {
        var user = ActiveVerifiedUser();
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _passwordHasher.Setup(p => p.Verify("correct-password", user.PasswordHash)).Returns(true);
        _jwtTokenGenerator.Setup(j => j.GenerateToken(user)).Returns(("fake-jwt", DateTime.UtcNow.AddHours(1)));

        var result = await _sut.LoginAsync(new LoginRequestDto { EmailOrPhone = user.Email, Password = "correct-password" });

        result.AccessToken.Should().Be("fake-jwt");
        result.User.Email.Should().Be(user.Email);
        result.User.Role.Should().Be("Member");
    }

    [Fact]
    public async Task LoginAsync_WithUnknownUser_ThrowsUnauthorized()
    {
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(It.IsAny<string>(), default)).ReturnsAsync((User?)null);

        var act = () => _sut.LoginAsync(new LoginRequestDto { EmailOrPhone = "nobody@example.com", Password = "whatever" });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task LoginAsync_WithWrongPassword_ThrowsUnauthorized()
    {
        var user = ActiveVerifiedUser();
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _passwordHasher.Setup(p => p.Verify("wrong-password", user.PasswordHash)).Returns(false);

        var act = () => _sut.LoginAsync(new LoginRequestDto { EmailOrPhone = user.Email, Password = "wrong-password" });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task LoginAsync_WithDeactivatedAccount_ThrowsUnauthorized()
    {
        var user = ActiveVerifiedUser();
        user.IsActive = false;
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _passwordHasher.Setup(p => p.Verify("correct-password", user.PasswordHash)).Returns(true);

        var act = () => _sut.LoginAsync(new LoginRequestDto { EmailOrPhone = user.Email, Password = "correct-password" });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task RegisterAsync_WithNewEmailAndPhone_CreatesUnverifiedUserWithOtp()
    {
        _userRepository.Setup(r => r.ExistsWithEmailOrPhoneAsync("new@example.com", "03001234567", default)).ReturnsAsync(false);
        _passwordHasher.Setup(p => p.Hash("Passw0rd!")).Returns("hashed");

        var request = new RegisterRequestDto
        {
            FullName = "New User",
            Email = "new@example.com",
            Phone = "03001234567",
            Password = "Passw0rd!"
        };

        var result = await _sut.RegisterAsync(request);

        result.EmailOrPhone.Should().Be("new@example.com");
        result.OtpExpiresAtUtc.Should().BeAfter(DateTime.UtcNow);
        _userRepository.Verify(r => r.AddAsync(
            It.Is<User>(u => !u.IsEmailVerified && u.OtpCode != null && u.Wallet != null && u.Role == UserRole.Member),
            default), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_WithDuplicateEmail_ThrowsConflict()
    {
        _userRepository.Setup(r => r.ExistsWithEmailOrPhoneAsync("ayesha@example.com", "03001234567", default)).ReturnsAsync(true);

        var act = () => _sut.RegisterAsync(new RegisterRequestDto
        {
            FullName = "Ayesha Khan",
            Email = "ayesha@example.com",
            Phone = "03001234567",
            Password = "Passw0rd!"
        });

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task VerifyOtpAsync_WithCorrectUnexpiredCode_VerifiesAndLogsIn()
    {
        var user = ActiveVerifiedUser();
        user.IsEmailVerified = false;
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _jwtTokenGenerator.Setup(j => j.GenerateToken(user)).Returns(("fake-jwt", DateTime.UtcNow.AddHours(1)));

        var result = await _sut.VerifyOtpAsync(new VerifyOtpRequestDto { EmailOrPhone = user.Email, Code = "1234" });

        result.AccessToken.Should().Be("fake-jwt");
        user.IsEmailVerified.Should().BeTrue();
        user.OtpCode.Should().BeNull();
    }

    private Wallet WalletFor(User user, decimal balance = 0m)
    {
        var wallet = new Wallet { Id = Guid.NewGuid(), UserId = user.Id, Balance = balance };
        _walletRepository.Setup(w => w.GetTrackedByUserIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(wallet);
        return wallet;
    }

    private User UnverifiedUserWithOtp()
    {
        var user = ActiveVerifiedUser();
        user.IsEmailVerified = false;
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _jwtTokenGenerator.Setup(j => j.GenerateToken(user)).Returns(("fake-jwt", DateTime.UtcNow.AddHours(1)));
        return user;
    }

    [Fact]
    public async Task VerifyOtpAsync_FirstVerification_GrantsWelcomeCreditsWithALedgerEntry()
    {
        var user = UnverifiedUserWithOtp();
        var wallet = WalletFor(user);

        await _sut.VerifyOtpAsync(new VerifyOtpRequestDto { EmailOrPhone = user.Email, Code = "1234" });

        wallet.Balance.Should().Be(CreditPolicy.WelcomeCredits);
        user.WelcomeCreditsGrantedAtUtc.Should().NotBeNull();
        _walletRepository.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.WalletId == wallet.Id &&
            t.Type == CreditTransactionType.AdminAdjustment &&
            t.Amount == CreditPolicy.WelcomeCredits &&
            t.Description == "Welcome credits")), Times.Once);
        // Verification and the grant commit in the same save.
        _userRepository.Verify(r => r.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task VerifyOtpAsync_WhenAlreadyGranted_NeverPaysTwice()
    {
        var user = UnverifiedUserWithOtp();
        user.WelcomeCreditsGrantedAtUtc = DateTime.UtcNow.AddDays(-1);
        var wallet = WalletFor(user, balance: 70m);

        await _sut.VerifyOtpAsync(new VerifyOtpRequestDto { EmailOrPhone = user.Email, Code = "1234" });

        wallet.Balance.Should().Be(70m);
        _walletRepository.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
    }

    [Fact]
    public async Task VerifyOtpAsync_WithWrongCode_GrantsNothing()
    {
        var user = UnverifiedUserWithOtp();
        var wallet = WalletFor(user);

        var act = () => _sut.VerifyOtpAsync(new VerifyOtpRequestDto { EmailOrPhone = user.Email, Code = "0000" });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
        wallet.Balance.Should().Be(0m);
        user.WelcomeCreditsGrantedAtUtc.Should().BeNull();
    }

    [Fact]
    public async Task ResetPasswordAsync_ForAnAlreadyVerifiedMember_DoesNotGrantWelcomeCredits()
    {
        var user = ActiveVerifiedUser();
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _passwordHasher.Setup(p => p.Hash("NewPassw0rd!")).Returns("new-hash");
        var wallet = WalletFor(user, balance: 240m);

        await _sut.ResetPasswordAsync(new ResetPasswordRequestDto { EmailOrPhone = user.Email, Code = "1234", NewPassword = "NewPassw0rd!" });

        wallet.Balance.Should().Be(240m);
        _walletRepository.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
    }

    [Fact]
    public async Task ResetPasswordAsync_ForAnUnverifiedNewAccount_GrantsWelcomeCreditsOnce()
    {
        var user = UnverifiedUserWithOtp();
        _passwordHasher.Setup(p => p.Hash("NewPassw0rd!")).Returns("new-hash");
        var wallet = WalletFor(user);

        await _sut.ResetPasswordAsync(new ResetPasswordRequestDto { EmailOrPhone = user.Email, Code = "1234", NewPassword = "NewPassw0rd!" });

        wallet.Balance.Should().Be(CreditPolicy.WelcomeCredits);
        user.WelcomeCreditsGrantedAtUtc.Should().NotBeNull();
    }

    [Fact]
    public async Task VerifyOtpAsync_WithWrongCode_ThrowsUnauthorized()
    {
        var user = ActiveVerifiedUser();
        user.IsEmailVerified = false;
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);

        var act = () => _sut.VerifyOtpAsync(new VerifyOtpRequestDto { EmailOrPhone = user.Email, Code = "9999" });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task VerifyOtpAsync_WithExpiredCode_ThrowsUnauthorized()
    {
        var user = ActiveVerifiedUser();
        user.IsEmailVerified = false;
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);

        var act = () => _sut.VerifyOtpAsync(new VerifyOtpRequestDto { EmailOrPhone = user.Email, Code = "1234" });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task ResendOtpAsync_BeforeCooldownElapses_ThrowsConflict()
    {
        var user = ActiveVerifiedUser();
        user.IsEmailVerified = false;
        user.OtpSentAtUtc = DateTime.UtcNow;
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);

        var act = () => _sut.ResendOtpAsync(new ResendOtpRequestDto { EmailOrPhone = user.Email });

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task ForgotPasswordAsync_WithExistingAccount_IssuesAndPersistsAResetCode()
    {
        var user = ActiveVerifiedUser();
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);

        var result = await _sut.ForgotPasswordAsync(new ForgotPasswordRequestDto { EmailOrPhone = user.Email });

        result.EmailOrPhone.Should().Be(user.Email);
        user.OtpCode.Should().NotBeNull();
        user.OtpExpiresAtUtc.Should().BeAfter(DateTime.UtcNow);
        _userRepository.Verify(r => r.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task ForgotPasswordAsync_WithUnknownAccount_ReturnsSameShapeWithoutSaving()
    {
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(It.IsAny<string>(), default)).ReturnsAsync((User?)null);

        // Must not throw and must not leak that the account is missing — same
        // response shape as the happy path (account-enumeration defence).
        var result = await _sut.ForgotPasswordAsync(new ForgotPasswordRequestDto { EmailOrPhone = "nobody@example.com" });

        result.EmailOrPhone.Should().Be("nobody@example.com");
        _userRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ResetPasswordAsync_WithCorrectCode_SetsNewPasswordAndClearsCode()
    {
        var user = ActiveVerifiedUser();
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);
        _passwordHasher.Setup(p => p.Hash("NewPassw0rd!")).Returns("new-hash");

        await _sut.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            EmailOrPhone = user.Email,
            Code = "1234",
            NewPassword = "NewPassw0rd!"
        });

        user.PasswordHash.Should().Be("new-hash");
        user.OtpCode.Should().BeNull();
        user.IsEmailVerified.Should().BeTrue();
        _userRepository.Verify(r => r.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task ResetPasswordAsync_WithWrongCode_ThrowsUnauthorized()
    {
        var user = ActiveVerifiedUser();
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(5);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);

        var act = () => _sut.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            EmailOrPhone = user.Email,
            Code = "9999",
            NewPassword = "NewPassw0rd!"
        });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }

    [Fact]
    public async Task ResetPasswordAsync_WithExpiredCode_ThrowsUnauthorized()
    {
        var user = ActiveVerifiedUser();
        user.OtpCode = "1234";
        user.OtpExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
        _userRepository.Setup(r => r.GetByEmailOrPhoneAsync(user.Email, default)).ReturnsAsync(user);

        var act = () => _sut.ResetPasswordAsync(new ResetPasswordRequestDto
        {
            EmailOrPhone = user.Email,
            Code = "1234",
            NewPassword = "NewPassw0rd!"
        });

        await act.Should().ThrowAsync<UnauthorizedAppException>();
    }
}
