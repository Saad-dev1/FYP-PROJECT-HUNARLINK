using HunarLink.Application.Features.PublicStats.DTOs;

namespace HunarLink.Application.Features.PublicStats.Services;

public interface IPublicStatsService
{
    /// <summary>Live platform counts for the public landing page (no sign-in needed).</summary>
    Task<PlatformStatsDto> GetAsync(CancellationToken cancellationToken = default);
}
