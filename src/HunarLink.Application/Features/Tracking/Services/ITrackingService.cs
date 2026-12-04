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

    /// <summary>Provider: enters the requester's 4-digit code on arrival (physical jobs).</summary>
    Task<JobTrackingDto> ArriveAsync(Guid requestId, Guid currentUserId, ArriveDto body, CancellationToken cancellationToken = default);

    /// <summary>Provider: proposes a new amount after inspecting the job (once per job).</summary>
    Task<JobTrackingDto> ReviseQuoteAsync(Guid requestId, Guid currentUserId, ReviseQuoteDto body, CancellationToken cancellationToken = default);

    /// <summary>Requester: accepts (tops up or refunds the difference) or rejects (job cancelled, visit charge paid) the revised quote.</summary>
    Task<JobTrackingDto> RespondToRevisionAsync(Guid requestId, Guid currentUserId, bool accept, CancellationToken cancellationToken = default);
}
