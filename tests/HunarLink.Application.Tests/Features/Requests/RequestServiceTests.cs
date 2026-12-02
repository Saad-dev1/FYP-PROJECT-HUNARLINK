using FluentAssertions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Requests.DTOs;
using HunarLink.Application.Features.Requests.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Requests;

public class RequestServiceTests
{
    private readonly Mock<IServiceRequestRepository> _serviceRequestRepository = new();
    private readonly Mock<IReferenceDataRepository> _referenceDataRepository = new();
    private readonly Mock<IRatingRepository> _ratingRepository = new();
    private readonly Mock<IWalletRepository> _walletRepository = new();
    private readonly Mock<IActivityLogRepository> _activityLogRepository = new();
    private readonly Mock<ISkillProfileRepository> _skillProfileRepository = new();
    private readonly Mock<ILogger<RequestService>> _logger = new();
    private readonly RequestService _sut;

    private static readonly Guid CategoryId = Guid.NewGuid();
    private static readonly Guid LocationId = Guid.NewGuid();

    public RequestServiceTests()
    {
        _sut = new RequestService(
            _serviceRequestRepository.Object,
            _referenceDataRepository.Object,
            _ratingRepository.Object,
            _walletRepository.Object,
            _activityLogRepository.Object,
            _skillProfileRepository.Object,
            _logger.Object);

        // Members have a skill profile by default so bidding tests stay focused.
        _skillProfileRepository
            .Setup(s => s.HasAnyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Empty aggregate lookups by default so MapDetail works without extra setup.
        _ratingRepository
            .Setup(r => r.GetReceivedSummariesAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, (double Average, int Count)>());
        _serviceRequestRepository
            .Setup(r => r.CountCompletedJobsForProvidersAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int>());
    }

    private void SetupValidReferenceData()
    {
        _referenceDataRepository
            .Setup(r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Category> { new() { Id = CategoryId, Name = "Home Repair" } });
        _referenceDataRepository
            .Setup(r => r.GetLocationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Location> { new() { Id = LocationId, AreaName = "Gulberg" } });
    }

    private static CreateRequestDto ValidCreateDto() => new()
    {
        CategoryId = CategoryId,
        LocationId = LocationId,
        Title = "  Fix leaking tap  ",
        Description = "  Kitchen tap dripping.  ",
        CreditBudget = 50m
    };

    // ---------- CreateAsync ----------

    [Fact]
    public async Task CreateAsync_WithValidInput_PersistsOpenRequestAndTrimsText()
    {
        SetupValidReferenceData();
        var requesterId = Guid.NewGuid();

        var result = await _sut.CreateAsync(requesterId, ValidCreateDto());

        result.Status.Should().Be("Open");
        result.Title.Should().Be("Fix leaking tap");
        _serviceRequestRepository.Verify(r => r.AddAsync(
            It.Is<ServiceRequest>(sr =>
                sr.RequesterId == requesterId &&
                sr.Status == ServiceRequestStatus.Open &&
                sr.Title == "Fix leaking tap" &&
                sr.Description == "Kitchen tap dripping." &&
                sr.CreditBudget == 50m),
            It.IsAny<CancellationToken>()), Times.Once);
        _activityLogRepository.Verify(a => a.Add(It.Is<ActivityLog>(l => l.UserId == requesterId)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithUnknownCategory_ThrowsNotFound()
    {
        _referenceDataRepository
            .Setup(r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Category>());
        _referenceDataRepository
            .Setup(r => r.GetLocationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Location> { new() { Id = LocationId, AreaName = "Gulberg" } });

        var act = () => _sut.CreateAsync(Guid.NewGuid(), ValidCreateDto());

        await act.Should().ThrowAsync<NotFoundAppException>();
        _serviceRequestRepository.Verify(r => r.AddAsync(It.IsAny<ServiceRequest>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WithUnknownLocation_ThrowsNotFound()
    {
        _referenceDataRepository
            .Setup(r => r.GetActiveCategoriesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Category> { new() { Id = CategoryId, Name = "Home Repair" } });
        _referenceDataRepository
            .Setup(r => r.GetLocationsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Location>());

        var act = () => _sut.CreateAsync(Guid.NewGuid(), ValidCreateDto());

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    // ---------- GetDetailAsync ----------

    [Fact]
    public async Task GetDetailAsync_WhenMissing_ThrowsNotFound()
    {
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiceRequest?)null);

        var act = () => _sut.GetDetailAsync(Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    [Fact]
    public async Task GetDetailAsync_WhenCallerIsNeitherOwnerNorBidder_ThrowsForbidden()
    {
        var request = OpenRequestWithBids(out _, out _);
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var act = () => _sut.GetDetailAsync(request.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<ForbiddenAppException>();
    }

    [Fact]
    public async Task GetDetailAsync_ForOwner_MarksBestValueAndAllowsAssign()
    {
        var request = OpenRequestWithBids(out var cheaperBid, out var dearerBid);
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var result = await _sut.GetDetailAsync(request.Id, request.RequesterId);

        result.CanAssign.Should().BeTrue();
        result.Bids.Should().HaveCount(2);
        // Best value = the lowest ask.
        result.Bids.Single(b => b.Id == cheaperBid.Id).IsBestValue.Should().BeTrue();
        result.Bids.Single(b => b.Id == dearerBid.Id).IsBestValue.Should().BeFalse();
    }

    // ---------- AssignBidAsync ----------

    [Fact]
    public async Task AssignBidAsync_HappyPath_TransitionsStatesDebitsWalletAndRecordsTransaction()
    {
        var request = OpenRequestWithBids(out var winning, out var other);
        _serviceRequestRepository
            .Setup(r => r.GetForAssignmentAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        var wallet = new Wallet { Id = Guid.NewGuid(), UserId = request.RequesterId, Balance = 240m };
        _walletRepository
            .Setup(w => w.GetTrackedByUserIdAsync(request.RequesterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(wallet);

        var result = await _sut.AssignBidAsync(request.Id, winning.Id, request.RequesterId);

        request.Status.Should().Be(ServiceRequestStatus.Assigned);
        request.AssignedBidId.Should().Be(winning.Id);
        winning.Status.Should().Be(BidStatus.Accepted);
        other.Status.Should().Be(BidStatus.Rejected);
        wallet.Balance.Should().Be(240m - winning.CreditAmount);

        _walletRepository.Verify(w => w.AddTransaction(It.Is<CreditTransaction>(t =>
            t.Type == CreditTransactionType.Spend &&
            t.Amount == winning.CreditAmount &&
            t.RelatedServiceRequestId == request.Id)), Times.Once);
        _activityLogRepository.Verify(a => a.Add(It.IsAny<ActivityLog>()), Times.Exactly(2));
        _serviceRequestRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        result.Status.Should().Be("Assigned");
    }

    [Fact]
    public async Task AssignBidAsync_WhenCallerIsNotOwner_ThrowsForbidden()
    {
        var request = OpenRequestWithBids(out var winning, out _);
        _serviceRequestRepository
            .Setup(r => r.GetForAssignmentAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var act = () => _sut.AssignBidAsync(request.Id, winning.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<ForbiddenAppException>();
        _serviceRequestRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AssignBidAsync_WhenRequestNotOpen_ThrowsConflict()
    {
        var request = OpenRequestWithBids(out var winning, out _);
        request.Status = ServiceRequestStatus.Assigned;
        _serviceRequestRepository
            .Setup(r => r.GetForAssignmentAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var act = () => _sut.AssignBidAsync(request.Id, winning.Id, request.RequesterId);

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task AssignBidAsync_WhenBidNotOnRequest_ThrowsNotFound()
    {
        var request = OpenRequestWithBids(out _, out _);
        _serviceRequestRepository
            .Setup(r => r.GetForAssignmentAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var act = () => _sut.AssignBidAsync(request.Id, Guid.NewGuid(), request.RequesterId);

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    [Fact]
    public async Task AssignBidAsync_WhenBalanceTooLow_ThrowsAndLeavesStateUnchanged()
    {
        var request = OpenRequestWithBids(out var winning, out var other);
        _serviceRequestRepository
            .Setup(r => r.GetForAssignmentAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _walletRepository
            .Setup(w => w.GetTrackedByUserIdAsync(request.RequesterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Wallet { Id = Guid.NewGuid(), UserId = request.RequesterId, Balance = 10m });

        var act = () => _sut.AssignBidAsync(request.Id, winning.Id, request.RequesterId);

        await act.Should().ThrowAsync<AppException>();
        request.Status.Should().Be(ServiceRequestStatus.Open);
        winning.Status.Should().Be(BidStatus.Submitted);
        other.Status.Should().Be(BidStatus.Submitted);
        _walletRepository.Verify(w => w.AddTransaction(It.IsAny<CreditTransaction>()), Times.Never);
        _serviceRequestRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- GetBidContextAsync ----------

    [Fact]
    public async Task GetBidContextAsync_WhenMissing_ThrowsNotFound()
    {
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ServiceRequest?)null);

        var act = () => _sut.GetBidContextAsync(Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    [Fact]
    public async Task GetBidContextAsync_ForEligibleProvider_CanBidWithStandingAndCurrentBids()
    {
        var request = OpenRequestWithBids(out _, out _);
        var providerId = Guid.NewGuid();
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _ratingRepository
            .Setup(r => r.GetReceivedSummaryAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((4.75, 8));
        _serviceRequestRepository
            .Setup(r => r.CountCompletedJobsForProvidersAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, int> { [providerId] = 22 });
        _walletRepository
            .Setup(w => w.GetBalanceAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(240m);

        var result = await _sut.GetBidContextAsync(request.Id, providerId);

        result.CanBid.Should().BeTrue();
        result.IsOwner.Should().BeFalse();
        result.AlreadyBid.Should().BeFalse();
        // Competing amounts, ascending — the "Current bids" hint.
        result.CurrentBids.Should().Equal(40m, 55m);
        result.Standing.Rating.Should().Be(4.8); // rounded to 1 dp
        result.Standing.RatingCount.Should().Be(8);
        result.Standing.CompletedJobs.Should().Be(22);
        result.Standing.Balance.Should().Be(240m);
    }

    [Fact]
    public async Task GetBidContextAsync_ForOwner_CanBidFalse()
    {
        var request = OpenRequestWithBids(out _, out _);
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var result = await _sut.GetBidContextAsync(request.Id, request.RequesterId);

        result.IsOwner.Should().BeTrue();
        result.CanBid.Should().BeFalse();
    }

    // ---------- PlaceBidAsync ----------

    [Fact]
    public async Task PlaceBidAsync_HappyPath_PersistsSubmittedBidAndLogsBothParties()
    {
        var request = OpenRequestWithBids(out _, out _);
        var providerId = Guid.NewGuid();
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _serviceRequestRepository
            .Setup(r => r.ProviderHasBidAsync(request.Id, providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.PlaceBidAsync(request.Id, providerId, new PlaceBidDto { CreditAmount = 45m, Message = "  Available this weekend.  " });

        result.Status.Should().Be("Submitted");
        result.CreditAmount.Should().Be(45m);
        _serviceRequestRepository.Verify(r => r.AddBidAsync(
            It.Is<Bid>(b =>
                b.ServiceRequestId == request.Id &&
                b.ProviderId == providerId &&
                b.CreditAmount == 45m &&
                b.Message == "Available this weekend." &&
                b.Status == BidStatus.Submitted),
            It.IsAny<CancellationToken>()), Times.Once);
        // One entry for the provider, one for the requester.
        _activityLogRepository.Verify(a => a.Add(It.Is<ActivityLog>(l => l.UserId == providerId)), Times.Once);
        _activityLogRepository.Verify(a => a.Add(It.Is<ActivityLog>(l => l.UserId == request.RequesterId)), Times.Once);
    }

    [Fact]
    public async Task PlaceBidAsync_WithoutASkillProfile_IsRejectedAndNoBidIsSaved()
    {
        var request = OpenRequestWithBids(out _, out _);
        var providerId = Guid.NewGuid();
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _skillProfileRepository
            .Setup(s => s.HasAnyAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var act = () => _sut.PlaceBidAsync(request.Id, providerId, new PlaceBidDto { CreditAmount = 45m });

        await act.Should().ThrowAsync<AppException>().WithMessage("*at least one skill*");
        _serviceRequestRepository.Verify(r => r.AddBidAsync(It.IsAny<Bid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetBidContextAsync_WithoutASkillProfile_CannotBid()
    {
        var request = OpenRequestWithBids(out _, out _);
        var providerId = Guid.NewGuid();
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _skillProfileRepository
            .Setup(s => s.HasAnyAsync(providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await _sut.GetBidContextAsync(request.Id, providerId);

        result.HasSkillProfile.Should().BeFalse();
        result.CanBid.Should().BeFalse();
    }

    [Fact]
    public async Task PlaceBidAsync_OnOwnRequest_ThrowsForbidden()
    {
        var request = OpenRequestWithBids(out _, out _);
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var act = () => _sut.PlaceBidAsync(request.Id, request.RequesterId, new PlaceBidDto { CreditAmount = 45m });

        await act.Should().ThrowAsync<ForbiddenAppException>();
        _serviceRequestRepository.Verify(r => r.AddBidAsync(It.IsAny<Bid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PlaceBidAsync_WhenRequestNotOpen_ThrowsConflict()
    {
        var request = OpenRequestWithBids(out _, out _);
        request.Status = ServiceRequestStatus.Assigned;
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);

        var act = () => _sut.PlaceBidAsync(request.Id, Guid.NewGuid(), new PlaceBidDto { CreditAmount = 45m });

        await act.Should().ThrowAsync<ConflictAppException>();
        _serviceRequestRepository.Verify(r => r.AddBidAsync(It.IsAny<Bid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task PlaceBidAsync_WhenProviderAlreadyBid_ThrowsConflict()
    {
        var request = OpenRequestWithBids(out _, out _);
        var providerId = Guid.NewGuid();
        _serviceRequestRepository
            .Setup(r => r.GetDetailAsync(request.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(request);
        _serviceRequestRepository
            .Setup(r => r.ProviderHasBidAsync(request.Id, providerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var act = () => _sut.PlaceBidAsync(request.Id, providerId, new PlaceBidDto { CreditAmount = 45m });

        await act.Should().ThrowAsync<ConflictAppException>();
        _serviceRequestRepository.Verify(r => r.AddBidAsync(It.IsAny<Bid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>An Open request owned by a fresh requester with two submitted bids (40 and 55 credits).</summary>
    private static ServiceRequest OpenRequestWithBids(out Bid cheaper, out Bid dearer)
    {
        var requesterId = Guid.NewGuid();
        cheaper = new Bid
        {
            Id = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            CreditAmount = 40m,
            Status = BidStatus.Submitted,
            Provider = new User { FullName = "Bilal Raza" }
        };
        dearer = new Bid
        {
            Id = Guid.NewGuid(),
            ProviderId = Guid.NewGuid(),
            CreditAmount = 55m,
            Status = BidStatus.Submitted,
            Provider = new User { FullName = "Hina Tariq" }
        };

        return new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequesterId = requesterId,
            Title = "Fix leaking tap",
            Description = "Kitchen tap dripping.",
            CreditBudget = 50m,
            Status = ServiceRequestStatus.Open,
            Category = new Category { Name = "Home Repair" },
            Location = new Location { AreaName = "Gulberg" },
            Bids = new List<Bid> { cheaper, dearer }
        };
    }
}
