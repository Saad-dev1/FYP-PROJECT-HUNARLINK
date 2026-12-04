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

        if (NeedsArrival(request))
        {
            throw new ConflictAppException("Enter the arrival code from the requester before starting.");
        }

        if (request.RevisionStatus == QuoteRevisionStatus.Pending)
        {
            throw new ConflictAppException("Wait for the requester to answer your revised quote.");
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

        if (request.RevisionStatus == QuoteRevisionStatus.Pending)
        {
            throw new ConflictAppException("Wait for the requester to answer your revised quote.");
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

    public async Task<JobTrackingDto> ArriveAsync(Guid requestId, Guid currentUserId, ArriveDto body, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);

        if (bid.ProviderId != currentUserId)
        {
            throw new ForbiddenAppException("Only the assigned provider can check in on arrival.");
        }

        EnsureNotCancelled(request);

        if (request.ServiceMode != ServiceMode.Physical || request.ArrivalCode is null)
        {
            throw new ConflictAppException("This job doesn't need an arrival check-in.");
        }

        if (request.ArrivedAtUtc.HasValue)
        {
            throw new ConflictAppException("You've already checked in for this job.");
        }

        if (request.Status != ServiceRequestStatus.Assigned)
        {
            throw new ConflictAppException($"You can't check in now: the job is {request.Status}.");
        }

        if (!string.Equals((body.Code ?? string.Empty).Trim(), request.ArrivalCode, StringComparison.Ordinal))
        {
            throw new AppException("That code doesn't match. Ask the requester for the 4-digit code on their Job Tracking screen.");
        }

        var now = DateTime.UtcNow;
        request.ArrivedAtUtc = now;

        StageActivity(bid.ProviderId, "Arrived on site", $"You checked in at \"{request.Title}\".", now);
        StageActivity(request.RequesterId, "Provider arrived",
            $"{ProviderName(bid)} arrived for \"{request.Title}\".", now);

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Provider {ProviderId} arrived for request {RequestId}.", bid.ProviderId, request.Id);
        return Map(request, bid, currentUserId);
    }

    public async Task<JobTrackingDto> ReviseQuoteAsync(Guid requestId, Guid currentUserId, ReviseQuoteDto body, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);

        if (bid.ProviderId != currentUserId)
        {
            throw new ForbiddenAppException("Only the assigned provider can revise the quote.");
        }

        EnsureNotCancelled(request);

        if (request.Status is not (ServiceRequestStatus.Assigned or ServiceRequestStatus.InProgress)
            || request.CompletionRequestedAtUtc.HasValue)
        {
            throw new ConflictAppException("The quote can only be revised before the work is marked complete.");
        }

        if (NeedsArrival(request))
        {
            throw new ConflictAppException("Check in with the arrival code first, then revise the quote after inspecting the job.");
        }

        if (request.RevisionStatus is not null)
        {
            throw new ConflictAppException("You've already sent a revised quote for this job (one per job).");
        }

        var reason = (body.Reason ?? string.Empty).Trim();
        if (reason.Length == 0)
        {
            throw new AppException("Explain what you found so the requester understands the new price.");
        }

        if (reason.Length > 300)
        {
            throw new AppException("Keep the reason under 300 characters.");
        }

        if (body.NewAmount <= 0 || body.NewAmount > CreditPolicy.MaxRevisedCreditAmount)
        {
            throw new AppException($"Enter a new amount between 1 and {CreditPolicy.MaxRevisedCreditAmount:0} credits.");
        }

        if (body.NewAmount == bid.CreditAmount)
        {
            throw new AppException("The new amount is the same as the agreed one.");
        }

        if (body.NewAmount < bid.VisitCharge)
        {
            throw new AppException("The new amount can't be less than your visit charge.");
        }

        var now = DateTime.UtcNow;
        request.OriginalCreditAmount = bid.CreditAmount;
        request.RevisedCreditAmount = body.NewAmount;
        request.RevisionReason = reason;
        request.RevisionStatus = QuoteRevisionStatus.Pending;
        request.RevisionRequestedAtUtc = now;

        StageActivity(bid.ProviderId, "Quote revised",
            $"You proposed {body.NewAmount:0.##} credits (was {bid.CreditAmount:0.##}) for \"{request.Title}\".", now);
        StageActivity(request.RequesterId, "Revised quote received",
            $"{ProviderName(bid)} proposed {body.NewAmount:0.##} credits (was {bid.CreditAmount:0.##}) for \"{request.Title}\". Reason: {reason}", now);

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Provider {ProviderId} revised request {RequestId} from {Old} to {New}.",
            bid.ProviderId, request.Id, bid.CreditAmount, body.NewAmount);
        return Map(request, bid, currentUserId);
    }

    public async Task<JobTrackingDto> RespondToRevisionAsync(Guid requestId, Guid currentUserId, bool accept, CancellationToken cancellationToken = default)
    {
        var request = await LoadAsync(requestId, cancellationToken);
        var bid = GetAssignedBid(request);

        if (request.RequesterId != currentUserId)
        {
            throw new ForbiddenAppException("Only the person who posted this request can answer the revised quote.");
        }

        EnsureNotCancelled(request);

        if (request.RevisionStatus != QuoteRevisionStatus.Pending || request.RevisedCreditAmount is null)
        {
            throw new ConflictAppException("There's no revised quote waiting for an answer.");
        }

        var requesterWallet = await _walletRepository.GetTrackedByUserIdAsync(request.RequesterId, cancellationToken)
            ?? throw new NotFoundAppException("We couldn't find your credit wallet.");

        var now = DateTime.UtcNow;
        var oldAmount = bid.CreditAmount;
        var newAmount = request.RevisedCreditAmount.Value;
        request.RevisionRespondedAtUtc = now;

        if (accept)
        {
            var difference = newAmount - oldAmount;
            if (difference > 0)
            {
                if (requesterWallet.Balance < difference)
                {
                    throw new ConflictAppException(
                        $"You need {difference:0.##} more credits to accept this quote, but your balance is {requesterWallet.Balance:0.##}.");
                }

                requesterWallet.Balance -= difference;
                _walletRepository.AddTransaction(new CreditTransaction
                {
                    WalletId = requesterWallet.Id,
                    Type = CreditTransactionType.Spend,
                    Amount = difference,
                    RelatedServiceRequestId = request.Id,
                    Description = $"Extra held for revised quote on \"{request.Title}\"",
                    TimestampUtc = now
                });
            }
            else
            {
                requesterWallet.Balance += -difference;
                _walletRepository.AddTransaction(new CreditTransaction
                {
                    WalletId = requesterWallet.Id,
                    Type = CreditTransactionType.Refund,
                    Amount = -difference,
                    RelatedServiceRequestId = request.Id,
                    Description = $"Lower revised quote on \"{request.Title}\"",
                    TimestampUtc = now
                });
            }

            bid.CreditAmount = newAmount;
            request.RevisionStatus = QuoteRevisionStatus.Accepted;

            StageActivity(request.RequesterId, "Revised quote accepted",
                $"You accepted {newAmount:0.##} credits for \"{request.Title}\".", now);
            StageActivity(bid.ProviderId, "Revised quote accepted",
                $"{request.Requester?.FullName ?? "The requester"} accepted {newAmount:0.##} credits for \"{request.Title}\".", now);
        }
        else
        {
            // Rejecting ends the job. The provider keeps the visit charge if
            // they checked in on site; everything else goes back to the requester.
            var visitPay = request.ArrivedAtUtc.HasValue ? Math.Min(bid.VisitCharge, oldAmount) : 0m;
            var refund = oldAmount - visitPay;

            request.RevisionStatus = QuoteRevisionStatus.Rejected;
            request.Status = ServiceRequestStatus.Cancelled;
            request.CancelledAtUtc = now;
            request.CancelledByUserId = request.RequesterId;
            request.CancellationReason = "Revised quote rejected";
            bid.Status = BidStatus.Rejected;

            if (refund > 0)
            {
                requesterWallet.Balance += refund;
                _walletRepository.AddTransaction(new CreditTransaction
                {
                    WalletId = requesterWallet.Id,
                    Type = CreditTransactionType.Refund,
                    Amount = refund,
                    RelatedServiceRequestId = request.Id,
                    Description = $"Refund for \"{request.Title}\" (revised quote rejected)",
                    TimestampUtc = now
                });
            }

            if (visitPay > 0)
            {
                var providerWallet = await _walletRepository.GetTrackedByUserIdAsync(bid.ProviderId, cancellationToken)
                    ?? throw new NotFoundAppException("We couldn't find the provider's credit wallet.");

                providerWallet.Balance += visitPay;
                _walletRepository.AddTransaction(new CreditTransaction
                {
                    WalletId = providerWallet.Id,
                    Type = CreditTransactionType.Earn,
                    Amount = visitPay,
                    RelatedServiceRequestId = request.Id,
                    Description = $"Visit charge for \"{request.Title}\"",
                    TimestampUtc = now
                });
            }

            StageActivity(request.RequesterId, "Revised quote rejected",
                $"You rejected the revised quote for \"{request.Title}\". {refund:0.##} credits returned"
                + (visitPay > 0 ? $", {visitPay:0.##} paid as the visit charge." : "."), now);
            StageActivity(bid.ProviderId, "Revised quote rejected",
                $"Your revised quote for \"{request.Title}\" was rejected, so the job is closed."
                + (visitPay > 0 ? $" You received the {visitPay:0.##}-credit visit charge." : string.Empty), now);
        }

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Requester {RequesterId} {Answer} the revised quote on request {RequestId}.",
            currentUserId, accept ? "accepted" : "rejected", request.Id);
        return Map(request, bid, currentUserId);
    }

    /// <summary>Physical job with an arrival code that the provider hasn't entered yet.</summary>
    private static bool NeedsArrival(ServiceRequest request) =>
        request.ServiceMode == ServiceMode.Physical && request.ArrivalCode is not null && !request.ArrivedAtUtc.HasValue;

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
        var revisionPending = request.RevisionStatus == QuoteRevisionStatus.Pending;

        return new JobTrackingDto
        {
            RequestId = request.Id,
            Title = request.Title,
            Area = request.Location?.AreaName ?? string.Empty,
            ProviderId = bid.ProviderId,
            Counterparty = isRequester ? ProviderName(bid) : request.Requester?.FullName ?? "Requester",
            Credits = bid.CreditAmount,
            Status = request.Status.ToString(),
            AwaitingConfirmation = awaiting,
            ViewerRole = isRequester ? "Requester" : "Provider",
            AssignedAtUtc = request.AssignedAtUtc,
            StartedAtUtc = request.StartedAtUtc,
            CompletionRequestedAtUtc = request.CompletionRequestedAtUtc,
            CompletedAtUtc = request.CompletedAtUtc,
            CanStart = isProvider && request.Status == ServiceRequestStatus.Assigned && !NeedsArrival(request) && !revisionPending,
            CanMarkComplete = isProvider && request.Status == ServiceRequestStatus.InProgress && !awaiting && !revisionPending,
            ServiceMode = request.ServiceMode.ToString(),
            VisitCharge = bid.VisitCharge,
            ArrivalCode = isRequester ? request.ArrivalCode : null,
            RequiresArrival = request.ServiceMode == ServiceMode.Physical && request.ArrivalCode is not null,
            ArrivedAtUtc = request.ArrivedAtUtc,
            CanArrive = isProvider && request.Status == ServiceRequestStatus.Assigned && NeedsArrival(request),
            CanReviseQuote = isProvider && !awaiting && request.RevisionStatus is null && !NeedsArrival(request)
                             && (request.Status == ServiceRequestStatus.Assigned || request.Status == ServiceRequestStatus.InProgress),
            CanRespondToRevision = isRequester && revisionPending && request.Status != ServiceRequestStatus.Cancelled,
            Revision = request.RevisionStatus is null || request.RevisedCreditAmount is null
                ? null
                : new QuoteRevisionDto
                {
                    OriginalCredits = request.OriginalCreditAmount ?? bid.CreditAmount,
                    RevisedCredits = request.RevisedCreditAmount.Value,
                    Reason = request.RevisionReason ?? string.Empty,
                    Status = request.RevisionStatus.Value.ToString(),
                    RequestedAtUtc = request.RevisionRequestedAtUtc ?? DateTime.UtcNow
                },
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
