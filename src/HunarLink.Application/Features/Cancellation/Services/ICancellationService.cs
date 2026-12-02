using HunarLink.Application.Features.Cancellation.DTOs;

namespace HunarLink.Application.Features.Cancellation.Services;

/// <summary>
/// Cancelling a request or job, and giving back the credits held for it
/// (FR-7). This is the other half of escrow: assignment holds the credits, and
/// either completion releases them to the provider or cancellation returns
/// them to the requester, in the same atomic save as the status change.
/// </summary>
public interface ICancellationService
{
    /// <summary>
    /// Cancels the request/job on behalf of the caller. Rules:
    /// the requester may cancel while it is Open or Assigned; the assigned
    /// provider may back out while it is Assigned or InProgress (not once they've
    /// marked it done); completed or already-cancelled jobs can't be cancelled.
    /// Any escrowed credits are refunded to the requester.
    /// </summary>
    Task<CancelResultDto> CancelAsync(Guid requestId, Guid currentUserId, CancelRequestDto request, CancellationToken cancellationToken = default);
}
