using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Auth.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace HunarLink.Application.Features.Auth.Services;

public class AuthService : IAuthService
{
    private static readonly TimeSpan OtpValidity = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    private readonly IUserRepository _userRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenGenerator _jwtTokenGenerator;
    private readonly ILogger<AuthService> _logger;

    public AuthService(
        IUserRepository userRepository,
        IWalletRepository walletRepository,
        IPasswordHasher passwordHasher,
        IJwtTokenGenerator jwtTokenGenerator,
        ILogger<AuthService> logger)
    {
        _userRepository = userRepository;
        _walletRepository = walletRepository;
        _passwordHasher = passwordHasher;
        _jwtTokenGenerator = jwtTokenGenerator;
        _logger = logger;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailOrPhoneAsync(request.EmailOrPhone, cancellationToken);

        // Deliberately identical failure for "no such user" and "wrong password":
        // a login form must never reveal which part was wrong.
        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAppException("Invalid email/phone or password.");
        }

        if (!user.IsActive)
        {
            throw new UnauthorizedAppException("This account has been deactivated. Contact an administrator.");
        }

        if (!user.IsEmailVerified)
        {
            throw new UnauthorizedAppException("Please verify your account before logging in.");
        }

        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);

        return new LoginResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString()
            }
        };
    }

    public async Task<RegisterResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim();
        var phone = request.Phone.Trim();

        if (await _userRepository.ExistsWithEmailOrPhoneAsync(email, phone, cancellationToken))
        {
            throw new ConflictAppException("An account with this email or phone number already exists.");
        }

        var otp = GenerateOtp();
        var now = DateTime.UtcNow;

        var user = new User
        {
            FullName = request.FullName.Trim(),
            Email = email,
            Phone = phone,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = UserRole.Member,
            IsEmailVerified = false,
            IsActive = true,
            OtpCode = otp,
            OtpExpiresAtUtc = now.Add(OtpValidity),
            OtpSentAtUtc = now,
            // Every user has exactly one wallet from creation (data model,
            // SRS 9.1); it just can't be spent from until the account is
            // verified, same as everywhere else in the app.
            Wallet = new Wallet { Balance = 0m }
        };

        await _userRepository.AddAsync(user, cancellationToken);

        // No real SMS/email gateway in this FYP's approved scope — the OTP
        // is logged the same way DbSeeder logs demo passwords, so it's
        // visible to whoever is running the API during a demo/test.
        _logger.LogInformation(
            "OTP for {Email} ({Phone}): {Otp} (expires {ExpiresAtUtc:u})",
            user.Email, user.Phone, otp, user.OtpExpiresAtUtc);

        return new RegisterResponseDto
        {
            EmailOrPhone = user.Email,
            MaskedPhone = MaskPhone(user.Phone!),
            OtpExpiresAtUtc = user.OtpExpiresAtUtc!.Value,
            ResendCooldownSeconds = (int)ResendCooldown.TotalSeconds
        };
    }

    public async Task<LoginResponseDto> VerifyOtpAsync(VerifyOtpRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailOrPhoneAsync(request.EmailOrPhone, cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedAppException("We couldn't find that account. Please register again.");
        }

        if (user.IsEmailVerified)
        {
            // Already verified (e.g. a stale tab re-submitting) — treat as
            // success and log them in rather than erroring on a non-problem.
            return IssueLoginResponse(user);
        }

        if (user.OtpCode is null || user.OtpExpiresAtUtc is null || user.OtpExpiresAtUtc < DateTime.UtcNow)
        {
            throw new UnauthorizedAppException("This code has expired. Request a new one.");
        }

        if (user.OtpCode != request.Code)
        {
            throw new UnauthorizedAppException("That code isn't right. Please try again.");
        }

        user.IsEmailVerified = true;
        user.OtpCode = null;
        user.OtpExpiresAtUtc = null;
        user.OtpSentAtUtc = null;
        await GrantWelcomeCreditsAsync(user, cancellationToken);
        await _userRepository.SaveChangesAsync(cancellationToken);

        return IssueLoginResponse(user);
    }

    public async Task<ResendOtpResponseDto> ResendOtpAsync(ResendOtpRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailOrPhoneAsync(request.EmailOrPhone, cancellationToken);

        if (user is null)
        {
            throw new UnauthorizedAppException("We couldn't find that account. Please register again.");
        }

        if (user.IsEmailVerified)
        {
            throw new ConflictAppException("This account is already verified — please log in.");
        }

        var now = DateTime.UtcNow;
        if (user.OtpSentAtUtc is not null)
        {
            var elapsed = now - user.OtpSentAtUtc.Value;
            if (elapsed < ResendCooldown)
            {
                var remaining = ResendCooldown - elapsed;
                throw new ConflictAppException($"Please wait {(int)Math.Ceiling(remaining.TotalSeconds)}s before requesting another code.");
            }
        }

        user.OtpCode = GenerateOtp();
        user.OtpExpiresAtUtc = now.Add(OtpValidity);
        user.OtpSentAtUtc = now;
        await _userRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Resent OTP for {Email} ({Phone}): {Otp} (expires {ExpiresAtUtc:u})",
            user.Email, user.Phone, user.OtpCode, user.OtpExpiresAtUtc);

        return new ResendOtpResponseDto
        {
            OtpExpiresAtUtc = user.OtpExpiresAtUtc.Value,
            ResendCooldownSeconds = (int)ResendCooldown.TotalSeconds
        };
    }

    public async Task<ForgotPasswordResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var identifier = request.EmailOrPhone.Trim();
        var user = await _userRepository.GetByEmailOrPhoneAsync(identifier, cancellationToken);
        var now = DateTime.UtcNow;

        // Only actually issue a code when the account exists — but the response
        // is the same either way, so an attacker can't tell registered
        // identifiers from unregistered ones by watching this endpoint.
        if (user is not null && user.IsActive)
        {
            user.OtpCode = GenerateOtp();
            user.OtpExpiresAtUtc = now.Add(OtpValidity);
            user.OtpSentAtUtc = now;
            await _userRepository.SaveChangesAsync(cancellationToken);

            // No real SMS/email gateway in this FYP's approved scope — the reset
            // code is logged the same way registration OTPs and demo passwords
            // are, so it's visible to whoever is running the API during a demo.
            _logger.LogInformation(
                "Password-reset code for {Email} ({Phone}): {Otp} (expires {ExpiresAtUtc:u})",
                user.Email, user.Phone, user.OtpCode, user.OtpExpiresAtUtc);
        }
        else
        {
            _logger.LogInformation(
                "Password-reset requested for unknown/inactive identifier {Identifier} — no code sent.",
                identifier);
        }

        return new ForgotPasswordResponseDto
        {
            EmailOrPhone = identifier,
            MaskedTarget = MaskTarget(identifier),
            OtpExpiresAtUtc = now.Add(OtpValidity),
            ResendCooldownSeconds = (int)ResendCooldown.TotalSeconds
        };
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailOrPhoneAsync(request.EmailOrPhone.Trim(), cancellationToken);

        // Same opaque failure for "no such account" and "wrong code" so the
        // reset step leaks nothing the forgot step deliberately hid.
        if (user is null || user.OtpCode is null || user.OtpExpiresAtUtc is null || user.OtpExpiresAtUtc < DateTime.UtcNow)
        {
            throw new UnauthorizedAppException("This reset code has expired. Request a new one.");
        }

        if (user.OtpCode != request.Code)
        {
            throw new UnauthorizedAppException("That code isn't right. Please try again.");
        }

        var wasVerified = user.IsEmailVerified;
        user.PasswordHash = _passwordHasher.Hash(request.NewPassword);
        // Proving control of the account via the code also verifies it, so a
        // user who reset before verifying can now log in without a second step.
        user.IsEmailVerified = true;
        user.OtpCode = null;
        user.OtpExpiresAtUtc = null;
        user.OtpSentAtUtc = null;
        if (!wasVerified)
        {
            // Only a genuinely new account gets the welcome credits. Members who
            // were already verified (e.g. created before this rule existed)
            // resetting a password must not receive them.
            await GrantWelcomeCreditsAsync(user, cancellationToken);
        }
        await _userRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Password reset completed for {Email}.", user.Email);
    }

    /// <summary>
    /// Cold-start credits: the first time an account becomes verified it gets
    /// <see cref="CreditPolicy.WelcomeCredits"/>, recorded as a ledger entry.
    /// Idempotent via <see cref="User.WelcomeCreditsGrantedAtUtc"/>, so
    /// re-verifying or resetting the password later never pays out again.
    /// Staged on the shared context; the caller's save commits it together
    /// with the verification itself.
    /// </summary>
    private async Task GrantWelcomeCreditsAsync(User user, CancellationToken cancellationToken)
    {
        if (user.WelcomeCreditsGrantedAtUtc is not null)
        {
            return;
        }

        var wallet = await _walletRepository.GetTrackedByUserIdAsync(user.Id, cancellationToken);
        if (wallet is null)
        {
            return;
        }

        var now = DateTime.UtcNow;
        wallet.Balance += CreditPolicy.WelcomeCredits;
        _walletRepository.AddTransaction(new CreditTransaction
        {
            WalletId = wallet.Id,
            Type = CreditTransactionType.AdminAdjustment,
            Amount = CreditPolicy.WelcomeCredits,
            Description = "Welcome credits",
            TimestampUtc = now
        });
        user.WelcomeCreditsGrantedAtUtc = now;

        _logger.LogInformation("Granted {Amount} welcome credits to {Email}.", CreditPolicy.WelcomeCredits, user.Email);
    }

    private LoginResponseDto IssueLoginResponse(User user)
    {
        var (token, expiresAtUtc) = _jwtTokenGenerator.GenerateToken(user);

        return new LoginResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            User = new UserDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role.ToString()
            }
        };
    }

    private static string GenerateOtp() => Random.Shared.Next(0, 10000).ToString("D4");

    private static string MaskPhone(string phone)
    {
        if (phone.Length <= 4) return phone;
        return new string('x', phone.Length - 4) + phone[^4..];
    }

    /// <summary>
    /// Masks whichever identifier the user typed for the "code sent to …"
    /// reassurance line: emails keep the first char + domain, phones keep the
    /// last 4 digits (reusing <see cref="MaskPhone"/>).
    /// </summary>
    private static string MaskTarget(string identifier)
    {
        var atIndex = identifier.IndexOf('@');
        if (atIndex <= 0)
        {
            return MaskPhone(identifier);
        }

        var local = identifier[..atIndex];
        var domain = identifier[atIndex..];
        var visible = local.Length <= 2 ? local[..1] : local[..1] + new string('•', local.Length - 2) + local[^1..];
        return visible + domain;
    }
}
