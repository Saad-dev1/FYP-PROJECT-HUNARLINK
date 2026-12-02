using FluentAssertions;
using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.CreditWallet.DTOs;
using HunarLink.Application.Features.CreditWallet.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.CreditWallet;

public class WalletServiceTests
{
    private readonly Mock<IWalletRepository> _wallets = new();
    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IServiceRequestRepository> _requests = new();
    private readonly Mock<IActivityLogRepository> _activity = new();
    private readonly Mock<ILogger<WalletService>> _logger = new();
    private readonly WalletService _sut;

    private readonly User _sender = new() { Id = Guid.NewGuid(), FullName = "Ayesha K.", Email = "ayesha@example.com", IsActive = true, IsEmailVerified = true, Role = UserRole.Member };
    private readonly User _recipient = new() { Id = Guid.NewGuid(), FullName = "Hina T.", Email = "hina@example.com", Phone = "03000000004", IsActive = true, IsEmailVerified = true, Role = UserRole.Member };
    private readonly Wallet _senderWallet;
    private readonly Wallet _recipientWallet;

    public WalletServiceTests()
    {
        _sut = new WalletService(_wallets.Object, _users.Object, _requests.Object, _activity.Object, _logger.Object);

        _senderWallet = new Wallet { Id = Guid.NewGuid(), UserId = _sender.Id, Balance = 200m };
        _recipientWallet = new Wallet { Id = Guid.NewGuid(), UserId = _recipient.Id, Balance = 50m };

        _users.Setup(u => u.GetByIdAsync(_sender.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_sender);
        _users.Setup(u => u.GetByEmailOrPhoneAsync("hina@example.com", It.IsAny<CancellationToken>())).ReturnsAsync(_recipient);
        _users.Setup(u => u.GetByEmailOrPhoneAsync("03000000004", It.IsAny<CancellationToken>())).ReturnsAsync(_recipient);
        _wallets.Setup(w => w.GetTrackedByUserIdAsync(_sender.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_senderWallet);
        _wallets.Setup(w => w.GetTrackedByUserIdAsync(_recipient.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_recipientWallet);
    }

    private static TransferRequestDto Transfer(decimal amount, string recipient = "hina@example.com", string? note = null)
        => new() { Recipient = recipient, Amount = amount, Note = note };

    // ---------- transfer: happy path ----------

    [Fact]
    public async Task TransferAsync_MovesCreditsAndWritesBothLedgerEntriesInOneSave()
    {
        var result = await _sut.TransferAsync(_sender.Id, Transfer(30m, note: "  For the tutoring  "));

        _senderWallet.Balance.Should().Be(170m);
        _recipientWallet.Balance.Should().Be(80m);
        result.NewBalance.Should().Be(170m);
        result.RecipientName.Should().Be("Hina T.");

        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.WalletId == _senderWallet.Id && t.Type == CreditTransactionType.TransferOut && t.Amount == 30m &&
            t.Description == "Transfer to Hina T. · For the tutoring")), Times.Once);
        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.WalletId == _recipientWallet.Id && t.Type == CreditTransactionType.TransferIn && t.Amount == 30m &&
            t.Description == "Transfer from Ayesha K. · For the tutoring")), Times.Once);
        _wallets.Verify(w => w.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Add(It.IsAny<ActivityLog>()), Times.Exactly(2));
    }

    [Fact]
    public async Task TransferAsync_CanFindTheRecipientByPhone()
    {
        await _sut.TransferAsync(_sender.Id, Transfer(10m, recipient: "03000000004"));

        _recipientWallet.Balance.Should().Be(60m);
    }

    [Fact]
    public async Task TransferAsync_CanSendTheWholeBalance()
    {
        await _sut.TransferAsync(_sender.Id, Transfer(200m));

        _senderWallet.Balance.Should().Be(0m);
    }

    // ---------- transfer: rejections change nothing ----------

    [Fact]
    public async Task TransferAsync_WithInsufficientCredits_IsRejectedWithoutMovingAnything()
    {
        var act = () => _sut.TransferAsync(_sender.Id, Transfer(250m));

        await act.Should().ThrowAsync<AppException>().WithMessage("*don't have enough credits*");
        _senderWallet.Balance.Should().Be(200m);
        _recipientWallet.Balance.Should().Be(50m);
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
        _wallets.Verify(w => w.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task TransferAsync_ToYourself_IsRejected()
    {
        _users.Setup(u => u.GetByEmailOrPhoneAsync("ayesha@example.com", It.IsAny<CancellationToken>())).ReturnsAsync(_sender);

        var act = () => _sut.TransferAsync(_sender.Id, Transfer(10m, recipient: "ayesha@example.com"));

        await act.Should().ThrowAsync<AppException>().WithMessage("*yourself*");
        _senderWallet.Balance.Should().Be(200m);
    }

    [Fact]
    public async Task TransferAsync_ToAnUnknownMember_IsNotFound()
    {
        var act = () => _sut.TransferAsync(_sender.Id, Transfer(10m, recipient: "nobody@example.com"));

        await act.Should().ThrowAsync<NotFoundAppException>();
        _wallets.Verify(w => w.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, true, UserRole.Member)]   // inactive
    [InlineData(true, false, UserRole.Member)]   // never verified
    [InlineData(true, true, UserRole.Admin)]     // admin accounts can't receive transfers
    public async Task TransferAsync_ToAnIneligibleAccount_LooksLikeNotFound(bool active, bool verified, UserRole role)
    {
        _recipient.IsActive = active;
        _recipient.IsEmailVerified = verified;
        _recipient.Role = role;

        var act = () => _sut.TransferAsync(_sender.Id, Transfer(10m));

        await act.Should().ThrowAsync<NotFoundAppException>();
        _recipientWallet.Balance.Should().Be(50m);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task TransferAsync_WithANonPositiveAmount_IsRejected(double amount)
    {
        var act = () => _sut.TransferAsync(_sender.Id, Transfer((decimal)amount));

        await act.Should().ThrowAsync<AppException>();
        _senderWallet.Balance.Should().Be(200m);
    }

    [Fact]
    public async Task TransferAsync_AboveTheLimit_IsRejected()
    {
        _senderWallet.Balance = 5000m;

        var act = () => _sut.TransferAsync(_sender.Id, Transfer(CreditPolicy.MaxTransferAmount + 1));

        await act.Should().ThrowAsync<AppException>().WithMessage("*at most*");
        _senderWallet.Balance.Should().Be(5000m);
    }

    [Fact]
    public void Validator_ChecksRecipientAmountLimitDecimalsAndNote()
    {
        var validator = new TransferRequestValidator();

        validator.Validate(Transfer(10m)).IsValid.Should().BeTrue();
        validator.Validate(Transfer(10m, recipient: "")).IsValid.Should().BeFalse();
        validator.Validate(Transfer(0m)).IsValid.Should().BeFalse();
        validator.Validate(Transfer(10.123m)).IsValid.Should().BeFalse();
        validator.Validate(Transfer(CreditPolicy.MaxTransferAmount + 1)).IsValid.Should().BeFalse();
        validator.Validate(Transfer(10m, note: new string('x', TransferRequestValidator.MaxNoteLength + 1))).IsValid.Should().BeFalse();
    }

    // ---------- summary ----------

    [Fact]
    public async Task GetSummaryAsync_ReportsBalanceEscrowAndThirtyDayTotals()
    {
        var now = DateTime.UtcNow;
        _wallets.Setup(w => w.GetBalanceAsync(_sender.Id, It.IsAny<CancellationToken>())).ReturnsAsync(200m);
        _requests.Setup(r => r.SumEscrowHeldAsync(_sender.Id, It.IsAny<CancellationToken>())).ReturnsAsync(42m);
        _wallets.Setup(w => w.GetTransactionsSinceAsync(_sender.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CreditTransaction>
            {
                new() { Type = CreditTransactionType.Earn, Amount = 100m, TimestampUtc = now.AddDays(-10) },
                new() { Type = CreditTransactionType.AdminAdjustment, Amount = 20m, TimestampUtc = now.AddDays(-9) },
                new() { Type = CreditTransactionType.Spend, Amount = 60m, TimestampUtc = now.AddDays(-5) },
                new() { Type = CreditTransactionType.TransferOut, Amount = 20m, TimestampUtc = now.AddDays(-4) },
                new() { Type = CreditTransactionType.Refund, Amount = 10m, TimestampUtc = now.AddDays(-2) }
            });

        var result = await _sut.GetSummaryAsync(_sender.Id);

        result.Balance.Should().Be(200m);
        result.EscrowHeld.Should().Be(42m);
        result.Earned30Days.Should().Be(120m);          // earn + bonus
        result.Spent30Days.Should().Be(70m);            // 60 + 20 - 10 refund
        result.Trend.Should().HaveCount(6);
        result.Trend.Last().Should().Be(200m);          // ends at the current balance
        result.MaxTransferAmount.Should().Be(CreditPolicy.MaxTransferAmount);
    }

    [Fact]
    public async Task GetSummaryAsync_WithNoHistory_HasAnEmptyTrendAndZeroTotals()
    {
        _wallets.Setup(w => w.GetBalanceAsync(_sender.Id, It.IsAny<CancellationToken>())).ReturnsAsync(0m);
        _wallets.Setup(w => w.GetTransactionsSinceAsync(_sender.Id, It.IsAny<DateTime>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CreditTransaction>());

        var result = await _sut.GetSummaryAsync(_sender.Id);

        result.Trend.Should().BeEmpty();
        result.Earned30Days.Should().Be(0m);
        result.Spent30Days.Should().Be(0m);
        result.MonthNet.Should().Be(0m);
    }

    // ---------- history ----------

    [Fact]
    public async Task GetTransactionsAsync_ReturnsSignedAmountsAndClampsThePageSize()
    {
        _wallets.Setup(w => w.GetTransactionsPageAsync(_sender.Id, 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CreditTransaction>
            {
                new() { Id = Guid.NewGuid(), Type = CreditTransactionType.Spend, Amount = 60m, Description = "Held for tutoring", TimestampUtc = DateTime.UtcNow },
                new() { Id = Guid.NewGuid(), Type = CreditTransactionType.Earn, Amount = 42m, Description = null, TimestampUtc = DateTime.UtcNow }
            });
        _wallets.Setup(w => w.CountTransactionsAsync(_sender.Id, It.IsAny<CancellationToken>())).ReturnsAsync(2);

        var page = await _sut.GetTransactionsAsync(_sender.Id, skip: -5, take: 5000);

        page.Total.Should().Be(2);
        page.Items[0].Amount.Should().Be(-60m);
        page.Items[1].Amount.Should().Be(42m);
        page.Items[1].Description.Should().Be("Credits earned");
    }
}
