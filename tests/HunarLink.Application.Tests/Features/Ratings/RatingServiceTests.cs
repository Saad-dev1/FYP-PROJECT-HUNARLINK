using FluentAssertions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Ratings.DTOs;
using HunarLink.Application.Features.Ratings.Services;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.Ratings;

public class RatingServiceTests
{
    private readonly Mock<IServiceRequestRepository> _requests = new();
    private readonly Mock<IRatingRepository> _ratings = new();
    private readonly Mock<IActivityLogRepository> _activity = new();
    private readonly Mock<ILogger<RatingService>> _logger = new();
    private readonly RatingService _sut;

    private readonly Guid _requesterId = Guid.NewGuid();
    private readonly Guid _providerId = Guid.NewGuid();
    private readonly Guid _strangerId = Guid.NewGuid();

    public RatingServiceTests()
    {
        _sut = new RatingService(_requests.Object, _ratings.Object, _activity.Object, _logger.Object);
    }

    private ServiceRequest Job(ServiceRequestStatus status = ServiceRequestStatus.Completed, bool assigned = true)
    {
        var request = new ServiceRequest
        {
            Id = Guid.NewGuid(),
            RequesterId = _requesterId,
            Requester = new User { Id = _requesterId, FullName = "Ayesha K." },
            Title = "Fix leaking tap",
            Status = status
        };
        if (assigned)
        {
            var bid = new Bid
            {
                Id = Guid.NewGuid(),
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

    // ---------- context ----------

    [Fact]
    public async Task GetContextAsync_ForTheRequester_RatesTheProvider()
    {
        var request = Job();

        var result = await _sut.GetContextAsync(request.Id, _requesterId);

        result.Counterparty.Should().Be("Bilal R.");
        result.CounterpartyRole.Should().Be("Provider");
        result.CanRate.Should().BeTrue();
        result.AlreadyRated.Should().BeFalse();
    }

    [Fact]
    public async Task GetContextAsync_ForTheProvider_RatesTheRequester()
    {
        var request = Job();

        var result = await _sut.GetContextAsync(request.Id, _providerId);

        result.Counterparty.Should().Be("Ayesha K.");
        result.CounterpartyRole.Should().Be("Requester");
        result.CanRate.Should().BeTrue();
    }

    [Fact]
    public async Task GetContextAsync_ForAStranger_IsForbidden()
    {
        var request = Job();

        var act = () => _sut.GetContextAsync(request.Id, _strangerId);

        await act.Should().ThrowAsync<ForbiddenAppException>();
    }

    [Fact]
    public async Task GetContextAsync_WhenAlreadyRated_ShowsTheExistingRatingAndCannotRate()
    {
        var request = Job();
        _ratings.Setup(r => r.GetByRaterAsync(request.Id, _requesterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Rating { Score = 4, Comment = "Good" });

        var result = await _sut.GetContextAsync(request.Id, _requesterId);

        result.AlreadyRated.Should().BeTrue();
        result.CanRate.Should().BeFalse();
        result.ExistingScore.Should().Be(4);
        result.ExistingComment.Should().Be("Good");
    }

    [Fact]
    public async Task GetContextAsync_BeforeCompletion_CannotRateYet()
    {
        var request = Job(ServiceRequestStatus.InProgress);

        var result = await _sut.GetContextAsync(request.Id, _requesterId);

        result.CanRate.Should().BeFalse();
    }

    [Fact]
    public async Task GetContextAsync_ForAnUnassignedRequest_IsConflict()
    {
        var request = Job(ServiceRequestStatus.Open, assigned: false);

        var act = () => _sut.GetContextAsync(request.Id, _requesterId);

        await act.Should().ThrowAsync<ConflictAppException>();
    }

    [Fact]
    public async Task GetContextAsync_MissingJob_IsNotFound()
    {
        var act = () => _sut.GetContextAsync(Guid.NewGuid(), _requesterId);

        await act.Should().ThrowAsync<NotFoundAppException>();
    }

    // ---------- submit ----------

    [Fact]
    public async Task SubmitAsync_ByRequester_SavesRatingOfTheProviderAndNotifiesBoth()
    {
        var request = Job();

        var result = await _sut.SubmitAsync(request.Id, _requesterId, new SubmitRatingDto { Score = 5, Comment = "  Great work  " });

        _ratings.Verify(r => r.AddAsync(It.Is<Rating>(x =>
            x.ServiceRequestId == request.Id &&
            x.RaterId == _requesterId &&
            x.RateeId == _providerId &&
            x.Score == 5 &&
            x.Comment == "Great work"), It.IsAny<CancellationToken>()), Times.Once);
        _activity.Verify(a => a.Add(It.Is<ActivityLog>(l => l.UserId == _providerId && l.Action == "New review")), Times.Once);
        _activity.Verify(a => a.Add(It.Is<ActivityLog>(l => l.UserId == _requesterId)), Times.Once);
        result.AlreadyRated.Should().BeTrue();
        result.CanRate.Should().BeFalse();
    }

    [Fact]
    public async Task SubmitAsync_ByProvider_RatesTheRequester()
    {
        var request = Job();

        await _sut.SubmitAsync(request.Id, _providerId, new SubmitRatingDto { Score = 4 });

        _ratings.Verify(r => r.AddAsync(It.Is<Rating>(x => x.RaterId == _providerId && x.RateeId == _requesterId && x.Comment == null),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData(ServiceRequestStatus.Assigned)]
    [InlineData(ServiceRequestStatus.InProgress)]
    [InlineData(ServiceRequestStatus.Cancelled)]
    public async Task SubmitAsync_BeforeTheJobIsCompleted_IsRejected(ServiceRequestStatus status)
    {
        var request = Job(status);

        var act = () => _sut.SubmitAsync(request.Id, _requesterId, new SubmitRatingDto { Score = 5 });

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*completed*");
        _ratings.Verify(r => r.AddAsync(It.IsAny<Rating>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SubmitAsync_Twice_IsRejected()
    {
        var request = Job();
        _ratings.Setup(r => r.GetByRaterAsync(request.Id, _requesterId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Rating { Score = 5 });

        var act = () => _sut.SubmitAsync(request.Id, _requesterId, new SubmitRatingDto { Score = 3 });

        await act.Should().ThrowAsync<ConflictAppException>().WithMessage("*already rated*");
        _ratings.Verify(r => r.AddAsync(It.IsAny<Rating>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SubmitAsync_ByAStranger_IsForbidden()
    {
        var request = Job();

        var act = () => _sut.SubmitAsync(request.Id, _strangerId, new SubmitRatingDto { Score = 1 });

        await act.Should().ThrowAsync<ForbiddenAppException>();
        _ratings.Verify(r => r.AddAsync(It.IsAny<Rating>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ---------- validation ----------

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void Validator_OnlyAllowsOneToFiveStars(int score, bool valid)
    {
        new SubmitRatingValidator().Validate(new SubmitRatingDto { Score = score }).IsValid.Should().Be(valid);
    }

    [Fact]
    public void Validator_RejectsAnOverlongComment()
    {
        var validator = new SubmitRatingValidator();

        validator.Validate(new SubmitRatingDto { Score = 5, Comment = new string('x', SubmitRatingValidator.MaxCommentLength + 1) })
            .IsValid.Should().BeFalse();
    }
}
