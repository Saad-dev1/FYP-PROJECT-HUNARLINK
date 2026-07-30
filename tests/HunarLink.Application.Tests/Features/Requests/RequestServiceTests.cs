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
            _logger.Object);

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
