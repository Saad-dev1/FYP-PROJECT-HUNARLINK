using HunarLink.Application.Features.Explore.DTOs;

namespace HunarLink.Application.Features.Explore.Services;

public interface IExploreService
{
    /// <summary>Categories and areas that populate the Explore filter panel.</summary>
    Task<ExploreFiltersDto> GetFiltersAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Open requests matching the supplied filters, excluding the caller's own
    /// requests (SRS FR-4: a user can't bid on a job they posted).
    /// </summary>
    Task<List<ExploreRequestDto>> GetOpenRequestsAsync(
        Guid currentUserId,
        Guid? locationId,
        Guid? categoryId,
        decimal? maxCredits,
        string? search,
        CancellationToken cancellationToken = default);
}
