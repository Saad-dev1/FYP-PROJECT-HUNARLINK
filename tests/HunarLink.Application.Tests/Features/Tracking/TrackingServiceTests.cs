using FluentAssertions;
using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Tracking.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Tracking;

public class TrackingServiceTests
{
    private readonly Mock<IServiceRequestRepository> _requests = new();
    private readonly Mock<IWalletRepository> _wallets = new();
    private readonly Mock<IActivityLogRepository> _activity = new();
    private readonly Mock<ILogger<TrackingService>> _logger = new();
    private readonly TrackingService _sut;

    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _providerId = Guid.NewGuid();
    private readonly Guid _strangerId = Guid.NewGuid();

    public TrackingServiceTests()
    {
        _sut = new TrackingService(_requests.Object, _wallets.Object, _activity.Object, _logger.Object);

        // By default the provider already has a finished job, so the first-job
        // bonus tests below opt in explicitly and the rest stay unchanged.
        SetPriorCompletedJobs(1);
    }

    private ServiceRequest JobIn(ServiceRequestStatus status, bool completionRequested = false)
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

        _requests
            .Setup(r => r.GetForTrackingAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        return request;
    }

    private void SetPriorCompletedJobs(int count)
    {
        _requests
            .Setup(r => r.CountCompletedJobsForProvidersAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(count == 0 ? new Dictionary<Guid, int>() : new Dictionary<Guid, int> { [_providerId] = count });
    }

    private Wallet ProviderWallet(decimal balance)
    {
        var wallet = new Wallet { Id = Guid.NewGuid(), UserId = _providerId, Balance = balance };
        _wallets
            .Setup(w => w.GetTrackedByUserIdAsync(_providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(wallet);
        return wallet;
    }

    // ---------- GetAsync ----------

    [Fact]
    public async Task GetAsync_ForStranger_IsForbidden()
    {
        var request = JobIn(ServiceRequestStatus.Assigned);

        var act = () => _sut.GetAsync(request.Id, _strangerId);

        await act.Should().ThrowAsync<ForbiddenAppException>();
    }

    [Fact]
    public async Task GetAsync_MissingJob_IsNotFound()
    {
        var act = () => _sut.GetAsync(Guid.NewGuid(), _requesterId);

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    [Fact]
    public async Task GetAsync_OpenRequestWithNoAssignment_IsConflict()
    {
        var request = JobIn(ServiceRequestStatus.Open);
        request.AssignedBidId = null;

        var act = () => _sut.GetAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task GetAsync_ExposesOnlyTheActionTheCallerMayTake()
    {
        var request = JobIn(ServiceRequestStatus.Assigned);

        var asProvider = await _sut.GetAsync(request.Id, _providerId);
        var asRequester = await _sut.GetAsync(request.Id, _requesterId);

        asProvider.CanStart.Should().BeTrue();
        asProvider.CanConfirm.Should().BeFalse();
        asProvider.Counterparty.Should().Be("Ayesha K.");
        asRequester.CanStart.Should().BeFalse();
        asRequester.CanConfirm.Should().BeFalse();
        asRequester.Counterparty.Should().Be("Bilal R.");
    }

    // ---------- StartAsync ----------

    [Fact]
    public async Task StartAsync_HappyPath_MovesToInProgressAndStampsStartTime()
    {
        var request = JobIn(ServiceRequestStatus.Assigned);

        var result = await _sut.StartAsync(request.Id, _providerId);

        request.Status.Should().Be(ServiceRequestStatus.InProgress);
        request.StartedAtUtc.Should().NotBeNull();
        result.Status.Should().Be("InProgress");
        result.CanMarkComplete.Should().BeTrue();
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Add(It.IsAny<ActivityLog>()), Times.Exactly(2));
    }

    [Fact]
    public async Task StartAsync_ByRequester_IsForbiddenAndChangesNothing()
    {
        var request = JobIn(ServiceRequestStatus.Assigned);

        var act = () => _sut.StartAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ForbiddenAppException>();
        request.Status.Should().Be(ServiceRequestStatus.Assigned);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(ServiceRequestStatus.InProgress)]
    [InlineData(ServiceRequestStatus.Completed)]
    public async Task StartAsync_WhenNotAssigned_IsRejected(ServiceRequestStatus status)
    {
        var request = JobIn(status);

        var act = () => _sut.StartAsync(request.Id, _providerId);

        await act.Should().ThrowAsync<ConflictAppException>();
        request.Status.Should().Be(status);
    }

    // ---------- MarkCompleteAsync ----------

    [Fact]
    public async Task MarkCompleteAsync_HappyPath_FlagsAwaitingConfirmationWithoutCompleting()
    {
        var request = JobIn(ServiceRequestStatus.InProgress);

        var result = await _sut.MarkCompleteAsync(request.Id, _providerId);

        request.Status.Should().Be(ServiceRequestStatus.InProgress);
        request.CompletionRequestedAtUtc.Should().NotBeNull();
        result.AwaitingConfirmation.Should().BeTrue();
        result.CanMarkComplete.Should().BeFalse();
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
    }

    [Fact]
    public async Task MarkCompleteAsync_SkippingStart_IsRejected()
    {
        var request = JobIn(ServiceRequestStatus.Assigned);

        var act = () => _sut.MarkCompleteAsync(request.Id, _providerId);

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*Start the job*");
        request.Status.Should().Be(ServiceRequestStatus.Assigned);
    }

    [Fact]
    public async Task MarkCompleteAsync_Twice_IsRejected()
    {
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);

        var act = () => _sut.MarkCompleteAsync(request.Id, _providerId);

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task MarkCompleteAsync_ByRequester_IsForbidden()
    {
        var request = JobIn(ServiceRequestStatus.InProgress);

        var act = () => _sut.MarkCompleteAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ForbiddenAppException>();
    }

    // ---------- ConfirmCompletionAsync (credit release, FR-7) ----------

    [Fact]
    public async Task ConfirmCompletionAsync_HappyPath_CompletesJobAndCreditsProviderInOneSave()
    {
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);
        var wallet = ProviderWallet(310m);

        var result = await _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        request.Status.Should().Be(ServiceRequestStatus.Completed);
        request.CompletedAtUtc.Should().NotBeNull();
        wallet.Balance.Should().Be(352m);
        result.Status.Should().Be("Completed");
        result.CanConfirm.Should().BeFalse();

        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.WalletId == wallet.Id &&
            t.Type == CreditTransactionType.Earn &&
            t.Amount == 42m &&
            t.RelatedServiceRequestId == request.Id)), Times.Once);

        // Status change, wallet and transaction all commit in a single save (atomic).
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Add(It.IsAny<ActivityLog>()), Times.Exactly(2));
    }

    // ---------- first-job bonus (cold start) ----------

    [Fact]
    public async Task ConfirmCompletionAsync_OnTheProvidersFirstJob_AddsTheBonusInTheSameSave()
    {
        SetPriorCompletedJobs(0);
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);
        request.Bids.Single().CreditAmount = CreditPolicy.FirstJobMinimumCredits + 22m;
        var wallet = ProviderWallet(100m);

        var result = await _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        wallet.Balance.Should().Be(100m + CreditPolicy.FirstJobMinimumCredits + 22m + CreditPolicy.FirstJobBonus);
        result.FirstJobBonusAwarded.Should().Be(CreditPolicy.FirstJobBonus);
        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.Type == CreditTransactionType.AdminAdjustment &&
            t.Amount == CreditPolicy.FirstJobBonus &&
            t.Description == "First completed job bonus")), Times.Once);
        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t => t.Type == CreditTransactionType.Earn)), Times.Once);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_OnALaterJob_GivesNoBonus()
    {
        SetPriorCompletedJobs(1);
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);
        var wallet = ProviderWallet(100m);

        var result = await _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        wallet.Balance.Should().Be(142m);
        result.FirstJobBonusAwarded.Should().BeNull();
        _wallets.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t => t.Type == CreditTransactionType.AdminAdjustment)), Times.Never);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_FirstJobBelowTheMinimum_GivesNoBonus()
    {
        SetPriorCompletedJobs(0);
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);
        request.Bids.Single().CreditAmount = CreditPolicy.FirstJobMinimumCredits - 1m;
        var wallet = ProviderWallet(100m);

        var result = await _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        wallet.Balance.Should().Be(100m + CreditPolicy.FirstJobMinimumCredits - 1m);
        result.FirstJobBonusAwarded.Should().BeNull();
    }

    // ---------- cancelled jobs ----------

    [Fact]
    public async Task GetAsync_ForACancelledJob_ShowsItWithNoActions()
    {
        var request = JobIn(ServiceRequestStatus.Cancelled);
        request.CancelledByUserId = _providerId;
        request.CancellationReason = "Fell ill";

        var result = await _sut.GetAsync(request.Id, _requesterId);

        result.Status.Should().Be("Cancelled");
        result.CancelledBy.Should().Be("Provider");
        result.CancellationReason.Should().Be("Fell ill");
        result.CanCancel.Should().BeFalse();
        result.CanStart.Should().BeFalse();
        result.CanConfirm.Should().BeFalse();
    }

    [Fact]
    public async Task StartAsync_OnACancelledJob_IsRejected()
    {
        var request = JobIn(ServiceRequestStatus.Cancelled);

        var act = () => _sut.StartAsync(request.Id, _providerId);

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*cancelled*");
    }

    [Fact]
    public async Task ConfirmCompletionAsync_OnACancelledJob_PaysNothing()
    {
        var request = JobIn(ServiceRequestStatus.Cancelled, completionRequested: true);
        var wallet = ProviderWallet(100m);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*cancelled*");
        wallet.Balance.Should().Be(100m);
    }

    [Theory]
    [InlineData(ServiceRequestStatus.Assigned, false, false, true)]
    [InlineData(ServiceRequestStatus.Assigned, false, true, true)]
    [InlineData(ServiceRequestStatus.InProgress, false, false, false)]
    [InlineData(ServiceRequestStatus.InProgress, false, true, true)]
    [InlineData(ServiceRequestStatus.InProgress, true, true, false)]
    public async Task GetAsync_CanCancel_FollowsTheCancellationRules(
        ServiceRequestStatus status, bool awaiting, bool viewerIsProvider, bool expected)
    {
        var request = JobIn(status, completionRequested: awaiting);
        var viewer = viewerIsProvider ? _providerId : _requesterId;

        var result = await _sut.GetAsync(request.Id, viewer);

        result.CanCancel.Should().Be(expected);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_BeforeProviderMarkedDone_IsRejectedAndPaysNothing()
    {
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: false);
        var wallet = ProviderWallet(310m);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ConflictAppException>();
        request.Status.Should().Be(ServiceRequestStatus.InProgress);
        wallet.Balance.Should().Be(310m);
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
        _requests.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_FromAssigned_IsRejected()
    {
        var request = JobIn(ServiceRequestStatus.Assigned);
        ProviderWallet(310m);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ConflictAppException>();
        request.Status.Should().Be(ServiceRequestStatus.Assigned);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_WhenAlreadyCompleted_NeverPaysTwice()
    {
        var request = JobIn(ServiceRequestStatus.Completed, completionRequested: true);
        var wallet = ProviderWallet(352m);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*already completed*");
        wallet.Balance.Should().Be(352m);
        _wallets.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_ByProvider_IsForbidden()
    {
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);
        var wallet = ProviderWallet(310m);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _providerId);

        await act.Should().ThrowAsync<ForbiddenAppException>();
        wallet.Balance.Should().Be(310m);
    }

    [Fact]
    public async Task ConfirmCompletionAsync_ByStranger_IsForbidden()
    {
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);
        ProviderWallet(310m);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _strangerId);

        await act.Should().ThrowAsync<ForbiddenAppException>();
    }

    [Fact]
    public async Task ConfirmCompletionAsync_WithoutProviderWallet_FailsBeforeChangingStatus()
    {
        var request = JobIn(ServiceRequestStatus.InProgress, completionRequested: true);

        var act = () => _sut.ConfirmCompletionAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<NotFoundAppException>();
        request.Status.Should().Be(ServiceRequestStatus.InProgress);
    }
}
