using HunarLink.Application.Features.Ratings.DTOs;

namespace HunarLink.Application.Features.Ratings.Services;

/// <summary>
/// Post-completion feedback (FR-9, UC-10): after a job is completed, each
/// party can rate the other once. Ratings feed the reputation shown on bids
/// and profiles.
/// </summary>
public interface IRatingService
{
    Task<RatingContextDto> GetContextAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);

    Task<RatingContextDto> SubmitAsync(Guid requestId, Guid currentUserId, SubmitRatingDto request, CancellationToken cancellationToken = default);
}
