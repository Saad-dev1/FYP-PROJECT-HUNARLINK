using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Jobs.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Exceptions;

namespace HunarLink.Application.Features.Jobs.Services;

public class JobsService : IJobsService
{
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IActivityLogRepository _activityLogRepository;
    private readonly IRatingRepository _ratingRepository;

    public JobsService(
        IServiceRequestRepository serviceRequestRepository,
        IActivityLogRepository activityLogRepository,
        IRatingRepository ratingRepository)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _activityLogRepository = activityLogRepository;
        _ratingRepository = ratingRepository;
    }

    public async Task<MyJobsDto> GetMyJobsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        // Every member both requests and provides, so each tab combines the
        // two sides; each row says which side the user is on.
        var activeRequests = await _serviceRequestRepository.GetActiveByRequesterAsync(userId, cancellationToken);
        var activeWork = await _serviceRequestRepository.GetActiveAssignedByProviderAsync(userId, cancellationToken);
        var bidsSent = await _serviceRequestRepository.GetSubmittedBidsForProviderAsync(userId, cancellationToken);
        var completedRequests = await _serviceRequestRepository.GetCompletedByRequesterAsync(userId, cancellationToken);
        var completedWork = await _serviceRequestRepository.GetCompletedByProviderAsync(userId, cancellationToken);

        var completed = completedRequests.Select(MapRequesterRequestRow)
            .Concat(completedWork.Select(MapProviderRequestRow))
            .ToList();

        // "Rate" only where the caller hasn't already rated that job.
        var rated = await _ratingRepository.GetRatedRequestIdsAsync(userId, completed.Select(j => j.RequestId).ToList(), cancellationToken);
        foreach (var job in completed)
        {
            job.HasRated = rated.Contains(job.RequestId);
            job.CanRate = !job.HasRated;
        }

        return new MyJobsDto
        {
            Active = activeRequests.Select(MapRequesterRequestRow)
                .Concat(activeWork.Select(MapProviderRequestRow))
                .ToList(),
            BidsSent = bidsSent.Select(MapBidRow).ToList(),
            Completed = completed
        };
    }

    public async Task WithdrawBidAsync(Guid bidId, Guid providerId, CancellationToken cancellationToken = default)
    {
        var bid = await _serviceRequestRepository.GetBidForWithdrawAsync(bidId, cancellationToken);
        if (bid is null)
        {
            throw new NotFoundAppException("We couldn't find that bid.");
        }

        if (bid.ProviderId != providerId)
        {
            throw new ForbiddenAppException("You can only withdraw your own bids.");
        }

        if (bid.Status != BidStatus.Submitted)
        {
            throw new ConflictAppException("That bid can no longer be withdrawn — it's already been actioned.");
        }

        bid.Status = BidStatus.Withdrawn;

        _activityLogRepository.Add(new ActivityLog
        {
            UserId = providerId,
            Action = "Bid withdrawn",
            Details = $"You withdrew your bid of {bid.CreditAmount:0.##} credits on \"{bid.ServiceRequest?.Title}\".",
            TimestampUtc = DateTime.UtcNow
        });

        await _serviceRequestRepository.SaveChangesAsync(cancellationToken);
    }

    private static JobItemDto MapProviderRequestRow(ServiceRequest request)
    {
        var assignedBid = request.Bids.FirstOrDefault(b => b.Id == request.AssignedBidId);
        return new JobItemDto
        {
            RequestId = request.Id,
            Title = request.Title,
            Counterparty = request.Requester?.FullName ?? "Requester",
            Credits = assignedBid?.CreditAmount ?? request.CreditBudget,
            Status = request.Status.ToString(),
            Role = JobRole.Provider,
            CanWithdraw = false
        };
    }

    private static JobItemDto MapRequesterRequestRow(ServiceRequest request)
    {
        var assignedBid = request.AssignedBidId.HasValue
            ? request.Bids.FirstOrDefault(b => b.Id == request.AssignedBidId)
            : null;
        return new JobItemDto
        {
            RequestId = request.Id,
            Title = request.Title,
            Counterparty = assignedBid?.Provider?.FullName ?? "Awaiting bids",
            Credits = assignedBid?.CreditAmount ?? request.CreditBudget,
            Status = request.Status.ToString(),
            Role = JobRole.Requester,
            CanWithdraw = false
        };
    }

    private static JobItemDto MapBidRow(Bid bid) => new()
    {
        RequestId = bid.ServiceRequestId,
        BidId = bid.Id,
        Title = bid.ServiceRequest?.Title ?? "Request",
        Counterparty = bid.ServiceRequest?.Requester?.FullName ?? "Requester",
        Credits = bid.CreditAmount,
        Status = bid.Status.ToString(),
        Role = JobRole.Provider,
        CanWithdraw = true
    };
}
