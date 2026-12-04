using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Cancellation.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;
using Microsoft.Extensions.Logging;

namespace HunarLink.Application.Features.Cancellation.Services;

public class CancellationService : ICancellationService
{
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly ILogger<CancellationService> _logger;

    public CancellationService(
        IServiceRequestRepository serviceRequestRepository,
        IWalletRepository walletRepository,
        IActivityLogRepository activityLogRepository,
        ILogger<CancellationService> logger)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _walletRepository = walletRepository;
        _activityLogRepository = activityLogRepository;
        _logger = logger;
    }

    public async Task<CancelResultDto> CancelAsync(Guid requestId, Guid currentUserId, CancelRequestDto request, CancellationToken cancellationToken = default)
    {
        var job = await _serviceRequestRepository.GetForTrackingAsync(requestId, cancellationToken);
        if (job is null)
        {
            throw new NotFoundAppException("We couldn't find that request.");
        }

        var assignedBid = job.AssignedBidId.HasValue
            ? job.Bids.FirstOrDefault(b => b.Id == job.AssignedBidId.Value)
            : null;

        var isRequester = job.RequesterId == currentUserId;
        var isProvider = assignedBid is not null && assignedBid.ProviderId == currentUserId;

        if (!isRequester && !isProvider)
        {
            throw new ForbiddenAppException("Only the requester or the assigned provider can cancel this.");
        }

        // ---- Who can cancel, and when ----
        switch (job.Status)
        {
            case ServiceRequestStatus.Completed:
                throw new ConflictAppException("This job is already completed, so it can't be cancelled.");
            case ServiceRequestStatus.Cancelled:
                throw new ConflictAppException("This has already been cancelled.");
            case ServiceRequestStatus.InProgress when isRequester:
                // Work has started. A requester walking away now would get the
                // credits back for work already done, and there is no automated
                // dispute resolution in scope, so they need the provider to
                // cancel (or they confirm completion).
                throw new ConflictAppException(
                    "Work has already started. Ask the provider to cancel, or confirm completion once it's done.");
            case ServiceRequestStatus.InProgress when job.CompletionRequestedAtUtc.HasValue:
                throw new ConflictAppException(
                    "You've already marked this job complete, so it can't be cancelled. Waiting for the requester to confirm.");
        }

        var previousStatus = job.Status;
        var now = DateTime.UtcNow;
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();

        job.Status = ServiceRequestStatus.Cancelled;
        job.CancelledAtUtc = now;
        job.CancelledByUserId = currentUserId;
        job.CancellationReason = reason;

        decimal refunded = 0m;

        if (previousStatus == ServiceRequestStatus.Open)
        {
            // Nothing was escrowed yet: just close the request to bidders.
            foreach (var bid in job.Bids.Where(b => b.Status == BidStatus.Submitted))
            {
                bid.Status = BidStatus.Rejected;
                StageActivity(bid.ProviderId, "Request cancelled",
                    $"\"{job.Title}\" was cancelled by the requester, so your bid is closed.", now);
            }

            StageActivity(job.RequesterId, "Request cancelled", $"You cancelled \"{job.Title}\".", now);
        }
        else
        {
            // Assigned or InProgress: the winning bid's credits were held at
            // assignment. Return them to the requester in this same save.
            var bid = assignedBid!;
            var wallet = await _walletRepository.GetTrackedByUserIdAsync(job.RequesterId, cancellationToken);
            if (wallet is null)
            {
                throw new NotFoundAppException("We couldn't find the requester's credit wallet.");
            }

            // Physical job and the provider already checked in on site: they
            // keep the visit charge they quoted; the rest goes back.
            var visitPay = job.ArrivedAtUtc.HasValue ? Math.Min(bid.VisitCharge, bid.CreditAmount) : 0m;
            refunded = bid.CreditAmount - visitPay;
            wallet.Balance += refunded;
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
                    RelatedServiceRequestId = job.Id,
                    Description = $"Visit charge for \"{job.Title}\"",
                    TimestampUtc = now
                });
                StageActivity(bid.ProviderId, "Visit charge paid",
                    $"You received the {visitPay:0.##}-credit visit charge for \"{job.Title}\".", now);
            }

            if (job.RevisionStatus == QuoteRevisionStatus.Pending)
            {
                job.RevisionStatus = QuoteRevisionStatus.Rejected;
                job.RevisionRespondedAtUtc = now;
            }

            _walletRepository.AddTransaction(new CreditTransaction
            {
                WalletId = wallet.Id,
                Type = CreditTransactionType.Refund,
                Amount = refunded,
                RelatedServiceRequestId = job.Id,
                Description = $"Refund for cancelled \"{job.Title}\"",
                TimestampUtc = now
            });

            bid.Status = isRequester ? BidStatus.Rejected : BidStatus.Withdrawn;

            var providerName = bid.Provider?.FullName ?? "The provider";
            var requesterName = job.Requester?.FullName ?? "The requester";
            var because = reason is null ? string.Empty : $" Reason: {reason}";

            if (isRequester)
            {
                StageActivity(job.RequesterId, "Job cancelled",
                    $"You cancelled \"{job.Title}\". {refunded:0.##} credits were returned to your wallet.", now);
                StageActivity(bid.ProviderId, "Job cancelled",
                    $"{requesterName} cancelled \"{job.Title}\".{because}", now);
            }
            else
            {
                StageActivity(bid.ProviderId, "Job cancelled", $"You cancelled \"{job.Title}\".", now);
                StageActivity(job.RequesterId, "Job cancelled",
                    $"{providerName} cancelled \"{job.Title}\". {refunded:0.##} credits were returned to your wallet.{because}", now);
            }
        }

        // One SaveChanges: status, bids, refund, wallet and the activity log
        // commit together or not at all. The concurrency tokens on Status and
        // Wallet.Balance make a racing double-cancel fail instead of refunding twice.
        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Request {RequestId} cancelled by {UserId} ({Role}); {Refunded} credits refunded.",
            job.Id, currentUserId, isRequester ? "Requester" : "Provider", refunded);

        return new CancelResultDto
        {
            RequestId = job.Id,
            Status = job.Status.ToString(),
            RefundedCredits = refunded
        };
    }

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
}
