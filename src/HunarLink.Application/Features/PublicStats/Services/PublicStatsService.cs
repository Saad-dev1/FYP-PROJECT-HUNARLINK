using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.PublicStats.DTOs;

namespace HunarLink.Application.Features.PublicStats.Services;

public class PublicStatsService : IPublicStatsService
{
    private readonly IPlatformStatsRepository _stats;

    public PublicStatsService(IPlatformStatsRepository stats)
    {
        _stats = stats;
    }

    public async Task<PlatformStatsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        return new PlatformStatsDto
        {
            ActiveMembers = await _stats.CountActiveMembersAsync(cancellationToken),
            OpenRequests = await _stats.CountOpenRequestsAsync(cancellationToken),
            BidsPlaced = await _stats.CountBidsPlacedAsync(cancellationToken)
        };
    }
}
