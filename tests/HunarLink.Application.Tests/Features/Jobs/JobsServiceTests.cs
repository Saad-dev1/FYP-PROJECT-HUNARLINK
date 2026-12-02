using FluentAssertions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Jobs.DTOs;
using HunarLink.Application.Features.Jobs.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Jobs;

public class JobsServiceTests
{
    private readonly Mock<IServiceRequestRepository> _requests = new();
    private readonly Mock<IActivityLogRepository> _activity = new();
    private readonly Mock<IRatingRepository> _ratings = new();
    private readonly JobsService _sut;
    private readonly Guid _me = Guid.NewGuid();

    public JobsServiceTests()
    {
        _sut = new JobsService(_requests.Object, _activity.Object, _ratings.Object);

        _ratings.Setup(r => r.GetRatedRequestIdsAsync(_me, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        _requests.Setup(r => r.GetActiveByRequesterAsync(_me, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ServiceRequest>());
        _requests.Setup(r => r.GetActiveAssignedByProviderAsync(_me, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ServiceRequest>());
        _requests.Setup(r => r.GetSubmittedBidsForProviderAsync(_me, It.IsAny<CancellationToken>())).ReturnsAsync(new List<Bid>());
        _requests.Setup(r => r.GetCompletedByRequesterAsync(_me, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ServiceRequest>());
        _requests.Setup(r => r.GetCompletedByProviderAsync(_me, It.IsAny<CancellationToken>())).ReturnsAsync(new List<ServiceRequest>());
    }

    private static ServiceRequest Request(string title, ServiceRequestStatus status, Guid? providerId = null)
    {
        var request = new ServiceRequest { Id = Guid.NewGuid(), Title = title, Status = status, CreditBudget = 50m };
        if (providerId is not null)
        {
            var bid = new Bid
            {
                Id = Guid.NewGuid(),
                ProviderId = providerId.Value,
                Provider = new User { FullName = "Provider P." },
                CreditAmount = 40m,
                Status = BidStatus.Accepted
            };
            request.Bids.Add(bid);
            request.AssignedBidId = bid.Id;
        }
        return request;
    }

    [Fact]
    public async Task GetMyJobsAsync_CombinesPostedRequestsAndAssignedWorkInTheActiveTab()
    {
        _requests.Setup(r => r.GetActiveByRequesterAsync(_me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ServiceRequest> { Request("Logo design", ServiceRequestStatus.Open) });
        _requests.Setup(r => r.GetActiveAssignedByProviderAsync(_me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ServiceRequest> { Request("Fix a tap", ServiceRequestStatus.InProgress, providerId: _me) });

        var result = await _sut.GetMyJobsAsync(_me);

        result.Active.Should().HaveCount(2);
        result.Active.Should().ContainSingle(j => j.Title == "Logo design" && j.Role == JobRole.Requester);
        result.Active.Should().ContainSingle(j => j.Title == "Fix a tap" && j.Role == JobRole.Provider);
    }

    [Fact]
    public async Task GetMyJobsAsync_CombinesCompletedWorkFromBothSides()
    {
        _requests.Setup(r => r.GetCompletedByRequesterAsync(_me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ServiceRequest> { Request("Math tutoring", ServiceRequestStatus.Completed, providerId: Guid.NewGuid()) });
        _requests.Setup(r => r.GetCompletedByProviderAsync(_me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ServiceRequest> { Request("Water heater", ServiceRequestStatus.Completed, providerId: _me) });

        var result = await _sut.GetMyJobsAsync(_me);

        result.Completed.Select(j => j.Role).Should().BeEquivalentTo(new[] { JobRole.Requester, JobRole.Provider });
    }

    [Fact]
    public async Task GetMyJobsAsync_OffersRatingOnlyOnCompletedJobsNotYetRated()
    {
        var rated = Request("Already rated", ServiceRequestStatus.Completed, providerId: _me);
        var unrated = Request("Not rated yet", ServiceRequestStatus.Completed, providerId: _me);
        _requests.Setup(r => r.GetCompletedByProviderAsync(_me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ServiceRequest> { rated, unrated });
        _ratings.Setup(r => r.GetRatedRequestIdsAsync(_me, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid> { rated.Id });

        var result = await _sut.GetMyJobsAsync(_me);

        result.Completed.Single(j => j.Title == "Already rated").Should().Match<JobItemDto>(j => j.HasRated && !j.CanRate);
        result.Completed.Single(j => j.Title == "Not rated yet").Should().Match<JobItemDto>(j => !j.HasRated && j.CanRate);
    }

    [Fact]
    public async Task GetMyJobsAsync_BidsSentAreAlwaysThePlacingMembersOwnBids()
    {
        _requests.Setup(r => r.GetSubmittedBidsForProviderAsync(_me, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Bid>
            {
                new()
                {
                    Id = Guid.NewGuid(), ProviderId = _me, CreditAmount = 30m, Status = BidStatus.Submitted,
                    ServiceRequest = Request("Math tutoring", ServiceRequestStatus.Open)
                }
            });

        var result = await _sut.GetMyJobsAsync(_me);

        result.BidsSent.Should().ContainSingle(j => j.Role == JobRole.Provider && j.CanWithdraw);
    }
}
