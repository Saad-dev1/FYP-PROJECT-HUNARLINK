using FluentAssertions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.PublicStats.Services;
using Moq;
using Xunit;

namespace HunarLink.Application.Tests.Features.PublicStats;

public class PublicStatsServiceTests
{
    [Fact]
    public async Task GetAsync_ReturnsTheThreeLiveCounts()
    {
        var repo = new Mock<IPlatformStatsRepository>();
        repo.Setup(r => r.CountActiveMembersAsync(It.IsAny<CancellationToken>())).ReturnsAsync(12);
        repo.Setup(r => r.CountOpenRequestsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(5);
        repo.Setup(r => r.CountBidsPlacedAsync(It.IsAny<CancellationToken>())).ReturnsAsync(31);

        var result = await new PublicStatsService(repo.Object).GetAsync();

        result.ActiveMembers.Should().Be(12);
        result.OpenRequests.Should().Be(5);
        result.BidsPlaced.Should().Be(31);
    }
}
