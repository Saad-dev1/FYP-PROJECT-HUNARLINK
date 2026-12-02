using FluentAssertions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Cancellation.DTOs;
using HunarLink.Application.Features.Cancellation.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Cancellation;

public class CancellationServiceTests
{
    private readonly Mock<IServiceRequestRepository> _requests = new();
    private readonly Mock<IWalletRepository> _wallets = new();
    private readonly Mock<IActivityLogRepository> _activity = new();
    private readonly Mock<ILogger<CancellationService>> _logger = new();
    private readonly CancellationService _sut;

    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _providerId = Guid.NewGuid();
    private readonly Guid _strangerId = Guid.NewGuid();

    public CancellationServiceTests()
    {
        _sut = new CancellationService(_requests.Object, _wallets.Object, _activity.Object, _logger.Object);
    }

    private ServiceRequest Job(ServiceRequestStatus status, bool assigned = true, bool completionRequested = false)
    {
        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequesterId = _requesterId,
            Requester = new User { Id = _requesterId, FullName = "Ayesha K." },
            Title = "Fix leaking tap",
            Status = status,
            CompletionRequestedAtUtc = completionRequested ? DateTime.UtcNow : null
        };

        if (assigned)
        {
            var bid = new Bid
            {
                Id = Guid.NewGuid(),
                ServiceRequestId = request.Id,
                ProviderId = _providerId,
                Provider = new User { Id = _providerId, FullName = "Bilal R." },
                CreditAmount = 42m,
                Status = BidStatus.Accepted
            };
            request.Bids.Add(bid);
            request.AssignedBidId = bid.Id;
        }

        _requests.Setup(r => r.GetForTrackingAsync(request.Id, It.IsAny<CancellationToken>())).ReturnsAsync(request);
        return request;
    }

    private Wallet RequesterWallet(decimal balance)
    {
        var wallet = new Wallet { Id = Guid.NewGuid(), UserId = _requesterId, Balance = balance };
        _wallets.Setup(w => w.GetTrackedByUserIdAsync(_requesterId, It.IsAny<CancellationToken>())).ReturnsAsync(wallet);
        return wallet;
    }

    // ---------- Open request: nothing escrowed ----------

    [Fact]
    public async Task CancelAsync_OpenRequestByOwner_ClosesBidsWithoutAnyRefund()
    {
        var request = Job(ServiceRequestStatus.Open, assigned: false);
        var pending = new Bid { Id = Guid.NewGuid(), ProviderId = _providerId, CreditAmount = 30m, Status = BidStatus.Submitted };
        request.Bids.Add(pending);
        var wallet = RequesterWallet(200m);

        var result = await _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto());

        request.Status.Should().Be(ServiceRequestStatus.Cancelled);
        pending.Status.Should().Be(BidStatus.Rejected);
        result.RefundedCredits.Should().Be(0m);
        wallet.Balance.Should().Be(200m);
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        // requester + the one bidder
        _activity.Verify(a => a.Add(It.IsAny<ActivityLog>()), Times.Exactly(2));
    }

    // ---------- Assigned / InProgress: escrow is refunded ----------

    [Fact]
    public async Task CancelAsync_AssignedJobByRequester_RefundsTheHeldCreditsInOneSave()
    {
        var request = Job(ServiceRequestStatus.Assigned);
        var wallet = RequesterWallet(198m);

        var result = await _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto { Reason = "  Plans changed  " });

        request.Status.Should().Be(ServiceRequestStatus.Cancelled);
        request.CancelledByUserId.Should().Be(_requesterId);
        request.CancelledAtUtc.Should().NotBeNull();
        request.CancellationReason.Should().Be("Plans changed");
        request.Bids.Single().Status.Should().Be(BidStatus.Rejected);
        wallet.Balance.Should().Be(240m);
        result.RefundedCredits.Should().Be(42m);
        result.Status.Should().Be("Cancelled");

        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.WalletId == wallet.Id &&
            t.Type == CreditTransactionType.Refund &&
            t.Amount == 42m &&
            t.RelatedServiceRequestId == request.Id)), Times.Once);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Add(It.IsAny<ActivityLog>()), Times.Exactly(2));
    }

    [Theory]
    [InlineData(ServiceRequestStatus.Assigned)]
    [InlineData(ServiceRequestStatus.InProgress)]
    public async Task CancelAsync_ByTheAssignedProvider_RefundsTheRequesterAndWithdrawsTheBid(ServiceRequestStatus status)
    {
        var request = Job(status);
        var wallet = RequesterWallet(198m);

        var result = await _sut.CancelAsync(request.Id, _providerId, new CancelRequestDto { Reason = "Fell ill" });

        request.Status.Should().Be(ServiceRequestStatus.Cancelled);
        request.CancelledByUserId.Should().Be(_providerId);
        request.Bids.Single().Status.Should().Be(BidStatus.Withdrawn);
        wallet.Balance.Should().Be(240m);
        result.RefundedCredits.Should().Be(42m);
        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t => t.Type == CreditTransactionType.Refund && t.Amount == 42m)), Times.Once);
    }

    // ---------- rules ----------

    [Fact]
    public async Task CancelAsync_RequesterAfterWorkStarted_IsRejectedAndRefundsNothing()
    {
        var request = Job(ServiceRequestStatus.InProgress);
        var wallet = RequesterWallet(198m);

        var act = () => _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto());

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*Work has already started*");
        request.Status.Should().Be(ServiceRequestStatus.InProgress);
        wallet.Balance.Should().Be(198m);
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CancelAsync_ProviderAfterMarkingItDone_IsRejected()
    {
        var request = Job(ServiceRequestStatus.InProgress, completionRequested: true);
        RequesterWallet(198m);

        var act = () => _sut.CancelAsync(request.Id, _providerId, new CancelRequestDto());

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*already marked this job complete*");
        request.Status.Should().Be(ServiceRequestStatus.InProgress);
    }

    [Fact]
    public async Task CancelAsync_CompletedJob_IsRejected()
    {
        var request = Job(ServiceRequestStatus.Completed);
        var wallet = RequesterWallet(198m);

        var act = () => _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto());

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*already completed*");
        wallet.Balance.Should().Be(198m);
    }

    [Fact]
    public async Task CancelAsync_Twice_NeverRefundsTwice()
    {
        var request = Job(ServiceRequestStatus.Assigned);
        var wallet = RequesterWallet(198m);

        await _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto());
        var again = () => _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto());

        await again.Should().ThrowAsync<ConflictAppException>().WithMessage("*already been cancelled*");
        wallet.Balance.Should().Be(240m);
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Once);
    }

    [Fact]
    public async Task CancelAsync_ByAStranger_IsForbidden()
    {
        var request = Job(ServiceRequestStatus.Assigned);
        var wallet = RequesterWallet(198m);

        var act = () => _sut.CancelAsync(request.Id, _strangerId, new CancelRequestDto());

        await act.Should().ThrowAsync<ForbiddenAppException>();
        request.Status.Should().Be(ServiceRequestStatus.Assigned);
        wallet.Balance.Should().Be(198m);
    }

    [Fact]
    public async Task CancelAsync_MissingRequest_IsNotFound()
    {
        var act = () => _sut.CancelAsync(Guid.NewGuid(), _requesterId, new CancelRequestDto());

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    [Fact]
    public async Task CancelAsync_WithoutARequesterWallet_FailsAndLeavesTheJobUntouchedInTheSave()
    {
        var request = Job(ServiceRequestStatus.Assigned);

        var act = () => _sut.CancelAsync(request.Id, _requesterId, new CancelRequestDto());

        await act.Should().ThrowAsync<NotFoundAppException>();
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void Validator_RejectsAnOverlongReason()
    {
        var validator = new CancelRequestValidator();

        validator.Validate(new CancelRequestDto { Reason = new string('x', CancelRequestValidator.MaxReasonLength + 1) })
            .IsValid.Should().BeFalse();
        validator.Validate(new CancelRequestDto { Reason = "Short reason" }).IsValid.Should().BeTrue();
        validator.Validate(new CancelRequestDto()).IsValid.Should().BeTrue();
    }
}
