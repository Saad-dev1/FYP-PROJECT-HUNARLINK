using HunarLink.Application.Features.Tracking.DTOs;

namespace HunarLink.Application.Features.Tracking.Services;

/// <summary>
/// Job completion workflow (FR-6 / UC-7): Assigned, InProgress, Completed,
/// strictly in sequence, with the escrowed credits released to the provider
/// atomically when the requester confirms (FR-7).
/// </summary>
public interface ITrackingService
{
    /// <summary>The job's timeline and the caller's available action. Visible only to its requester and assigned provider.</summary>
    Task<JobTrackingDto> GetAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>Provider: Assigned to InProgress.</summary>
    Task<JobTrackingDto> StartAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>Provider: flags the InProgress work as done, awaiting the requester's confirmation.</summary>
    Task<JobTrackingDto> MarkCompleteAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>Requester: InProgress to Completed, and the provider is credited (Earn) in the same transaction.</summary>
    Task<JobTrackingDto> ConfirmCompletionAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default);
}
