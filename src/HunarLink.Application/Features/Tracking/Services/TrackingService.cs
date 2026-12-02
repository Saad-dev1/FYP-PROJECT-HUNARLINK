using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Tracking.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace HunarLink.Application.Features.Tracking.Services;

public class TrackingService : ITrackingService
{
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly ILogger<TrackingService> _logger;

    public TrackingService(
        IServiceRequestRepository serviceRequestRepository,
        IWalletRepository walletRepository,
        IActivityLogRepository activityLogRepository,
        ILogger<TrackingService> logger)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _walletRepository = walletRepository;
        _activityLogRepository = activityLogRepository;
        _logger = logger;
    }

    public async Task<JobTrackingDto> GetAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);
        EnsureParticipant(request, bid, currentUserId);

        return Map(request, bid, currentUserId);
    }

    public async Task<JobTrackingDto> StartAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);

        if (bid.ProviderId != currentUserId)
        {
            throw new ForbiddenAppException("Only the assigned provider can start this job.");
        }

        EnsureNotCancelled(request);

        // Out-of-sequence transitions are rejected (SRS UC-7, architecture section 8).
        if (request.Status != ServiceRequestStatus.Assigned)
        {
            throw new ConflictAppException(request.Status == ServiceRequestStatus.InProgress
                ? "This job has already been started."
                : $"This job can't be started: it is {request.Status}.");
        }

        var now = DateTime.UtcNow;
        request.Status = ServiceRequestStatus.InProgress;
        request.StartedAtUtc = now;

        StageActivity(bid.ProviderId, "Job started", $"You started work on \"{request.Title}\".", now);
        StageActivity(request.RequesterId, "Job started",
            $"{ProviderName(bid)} started work on \"{request.Title}\".", now);

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Provider {ProviderId} started request {RequestId}.", bid.ProviderId, request.Id);
        return Map(request, bid, currentUserId);
    }

    public async Task<JobTrackingDto> MarkCompleteAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);

        if (bid.ProviderId != currentUserId)
        {
            throw new ForbiddenAppException("Only the assigned provider can mark this job complete.");
        }

        EnsureNotCancelled(request);

        // Assigned straight to Completed (skipping InProgress) is rejected.
        if (request.Status != ServiceRequestStatus.InProgress)
        {
            throw new ConflictAppException(request.Status == ServiceRequestStatus.Assigned
                ? "Start the job before marking it complete."
                : $"This job can't be marked complete: it is {request.Status}.");
        }

        if (request.CompletionRequestedAtUtc.HasValue)
        {
            throw new ConflictAppException("You've already marked this job complete. Waiting for the requester to confirm.");
        }

        var now = DateTime.UtcNow;
        request.CompletionRequestedAtUtc = now;

        StageActivity(bid.ProviderId, "Marked complete",
            $"You marked \"{request.Title}\" complete. Waiting for confirmation.", now);
        StageActivity(request.RequesterId, "Job marked complete",
            $"\"{request.Title}\" was marked complete. Confirm to release {bid.CreditAmount:0.##} credits.", now);

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Provider {ProviderId} marked request {RequestId} complete.", bid.ProviderId, request.Id);
        return Map(request, bid, currentUserId);
    }

    public async Task<JobTrackingDto> ConfirmCompletionAsync(Guid requestId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);

        if (request.RequesterId != currentUserId)
        {
            throw new ForbiddenAppException("Only the person who posted this request can confirm completion.");
        }

        EnsureNotCancelled(request);

        // Completing twice must never pay the provider twice.
        if (request.Status == ServiceRequestStatus.Completed)
        {
            throw new ConflictAppException("This job is already completed.");
        }

        if (request.Status != ServiceRequestStatus.InProgress || !request.CompletionRequestedAtUtc.HasValue)
        {
            throw new ConflictAppException("The provider hasn't marked this job complete yet.");
        }

        var providerWallet = await _walletRepository.GetTrackedByUserIdAsync(bid.ProviderId, cancellationToken);
        if (providerWallet is null)
        {
            throw new NotFoundAppException("We couldn't find the provider's credit wallet.");
        }

        var now = DateTime.UtcNow;

        // First-job bonus (cold start): counted before this job flips to
        // Completed, so "no completed jobs yet" means this is the first.
        var completedBefore = await _serviceRequestRepository.CountCompletedJobsForProvidersAsync(
            new[] { bid.ProviderId }, cancellationToken);
        var isFirstJob = !completedBefore.TryGetValue(bid.ProviderId, out var priorJobs) || priorJobs == 0;
        var earnsBonus = isFirstJob && bid.CreditAmount >= CreditPolicy.FirstJobMinimumCredits;

        // ---- State transition ----
        request.Status = ServiceRequestStatus.Completed;
        request.CompletedAtUtc = now;

        // ---- Credit release (FR-7; NFR-3): the escrow debited from the
        // requester at assignment is paid out to the provider. Staged on the
        // same context as the status change, so one SaveChanges commits both
        // or neither. ----
        providerWallet.Balance += bid.CreditAmount;
        _walletRepository.AddTransaction(new CreditTransaction
        {
            WalletId = providerWallet.Id,
            Type = CreditTransactionType.Earn,
            Amount = bid.CreditAmount,
            RelatedServiceRequestId = request.Id,
            Description = $"Earned for \"{request.Title}\"",
            TimestampUtc = now
        });

        if (earnsBonus)
        {
            providerWallet.Balance += CreditPolicy.FirstJobBonus;
            _walletRepository.AddTransaction(new CreditTransaction
            {
                WalletId = providerWallet.Id,
                Type = CreditTransactionType.AdminAdjustment,
                Amount = CreditPolicy.FirstJobBonus,
                RelatedServiceRequestId = request.Id,
                Description = "First completed job bonus",
                TimestampUtc = now
            });
            StageActivity(bid.ProviderId, "First job bonus",
                $"Bonus: {CreditPolicy.FirstJobBonus:0.##} extra credits for completing your first job.", now);
        }

        StageActivity(bid.ProviderId, "Credits earned",
            $"{bid.CreditAmount:0.##} credits added for \"{request.Title}\".", now);
        StageActivity(request.RequesterId, "Job completed",
            $"You confirmed \"{request.Title}\". {bid.CreditAmount:0.##} credits released to {ProviderName(bid)}.", now);

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Request {RequestId} completed; {Amount} credits released to provider {ProviderId}.",
            request.Id, bid.CreditAmount, bid.ProviderId);

        return Map(request, bid, currentUserId, earnsBonus ? CreditPolicy.FirstJobBonus : null);
    }

    // ---------- helpers ----------

    private async Task<ServiceRequest> LoadAsync(Guid requestId, CancellationToken cancellationToken)
    {
        var request = await _serviceRequestRepository.GetForTrackingAsync(requestId, cancellationToken);
        if (request is null)
        {
            throw new NotFoundAppException("We couldn't find that job.");
        }

        return request;
    }

    private static Bid GetAssignedBid(ServiceRequest request)
    {
        var bid = request.AssignedBidId.HasValue
            ? request.Bids.FirstOrDefault(b => b.Id == request.AssignedBidId.Value)
            : null;

        if (bid is null || request.Status == ServiceRequestStatus.Open)
        {
            throw new ConflictAppException("This request hasn't been assigned to a provider yet.");
        }

        return bid;
    }

    private static void EnsureParticipant(ServiceRequest request, Bid bid, Guid userId)
    {
        if (request.RequesterId != userId && bid.ProviderId != userId)
        {
            throw new ForbiddenAppException("You don't have access to this job.");
        }
    }

    private static void EnsureNotCancelled(ServiceRequest request)
    {
        if (request.Status == ServiceRequestStatus.Cancelled)
        {
            throw new ConflictAppException("This job was cancelled.");
        }
    }

    private static string ProviderName(Bid bid) => bid.Provider?.FullName ?? "The provider";

    private void StageActivity(Guid userId, string action, string details, DateTime now)
    {
        _activityLogRepository.Add(new ActivityLog
        {
            UserId = userId,
            Action = action,
            Details = details,
            TimestampUtc = now
        });
    }

    private static JobTrackingDto Map(ServiceRequest request, Bid bid, Guid currentUserId, decimal? bonusAwarded = null)
    {
        var isRequester = request.RequesterId == currentUserId;
        var isProvider = bid.ProviderId == currentUserId;
        var awaiting = request.Status == ServiceRequestStatus.InProgress && request.CompletionRequestedAtUtc.HasValue;

        return new JobTrackingDto
        {
            RequestId = request.Id,
            Title = request.Title,
            Area = request.Location?.AreaName ?? string.Empty,
            Counterparty = isRequester ? ProviderName(bid) : request.Requester?.FullName ?? "Requester",
            Credits = bid.CreditAmount,
            Status = request.Status.ToString(),
            AwaitingConfirmation = awaiting,
            ViewerRole = isRequester ? "Requester" : "Provider",
            AssignedAtUtc = request.AssignedAtUtc,
            StartedAtUtc = request.StartedAtUtc,
            CompletionRequestedAtUtc = request.CompletionRequestedAtUtc,
            CompletedAtUtc = request.CompletedAtUtc,
            CanStart = isProvider && request.Status == ServiceRequestStatus.Assigned,
            CanMarkComplete = isProvider && request.Status == ServiceRequestStatus.InProgress && !awaiting,
            CanConfirm = isRequester && awaiting,
            // Requester may cancel before work starts; the provider may back
            // out until they've marked the work done. Once work has started the
            // requester can't pull out unilaterally (no automated disputes).
            CanCancel = (isRequester && request.Status == ServiceRequestStatus.Assigned)
                        || (isProvider && (request.Status == ServiceRequestStatus.Assigned
                                           || (request.Status == ServiceRequestStatus.InProgress && !awaiting))),
            CancelledAtUtc = request.CancelledAtUtc,
            CancelledBy = request.CancelledByUserId is null
                ? null
                : request.CancelledByUserId == request.RequesterId ? "Requester" : "Provider",
            CancellationReason = request.CancellationReason,
            FirstJobBonusAwarded = bonusAwarded
        };
    }
}
