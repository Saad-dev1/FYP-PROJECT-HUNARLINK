using HunarLink.Application.Common;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Dashboard.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;

namespace HunarLink.Application.Features.Dashboard.Services;

public class DashboardService : IDashboardService
{
    private const int RecentActivityCount = 8;
    private const int TrendTransactionCount = 12;

    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IWalletRepository _walletRepository;
    private readonly IRatingRepository _ratingRepository;
    private readonly IActivityLogRepository _activityLogRepository;

    public DashboardService(
        IServiceRequestRepository serviceRequestRepository,
        IWalletRepository walletRepository,
        IRatingRepository ratingRepository,
        IActivityLogRepository activityLogRepository)
    {
        _serviceRequestRepository = serviceRequestRepository;
        _walletRepository = walletRepository;
        _ratingRepository = ratingRepository;
        _activityLogRepository = activityLogRepository;
    }

    public async Task<DashboardResponseDto> GetDashboardAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var balance = await _walletRepository.GetBalanceAsync(userId, cancellationToken);
        var (average, ratingCount) = await _ratingRepository.GetReceivedSummaryAsync(userId, cancellationToken);
        var activity = await _activityLogRepository.GetRecentForUserAsync(userId, RecentActivityCount, cancellationToken);
        var transactions = await _walletRepository.GetRecentTransactionsAsync(userId, TrendTransactionCount, cancellationToken);

        // Both sides of the exchange: requests this user posted, and jobs
        // assigned to them as the provider.
        var activeRequests = await _serviceRequestRepository.GetActiveByRequesterAsync(userId, cancellationToken);
        var activeWork = await _serviceRequestRepository.GetActiveAssignedByProviderAsync(userId, cancellationToken);
        var opportunities = await _serviceRequestRepository.CountOpenOpportunitiesForProviderAsync(userId, cancellationToken);

        var activeJobs =
            activeRequests.Count(r => r.Status is ServiceRequestStatus.Assigned or ServiceRequestStatus.InProgress)
            + activeWork.Count;

        return new DashboardResponseDto
        {
            CreditBalance = balance,
            Stats = new DashboardStatsDto
            {
                CreditBalance = balance,
                OpenCount = activeRequests.Count(r => r.Status == ServiceRequestStatus.Open),
                OpportunityCount = opportunities,
                ActiveJobs = activeJobs,
                Rating = average.HasValue ? Math.Round(average.Value, 1) : null,
                RatingCount = ratingCount
            },
            BalanceTrend = CreditMath.BuildTrend(transactions, balance),
            ActiveRequests = activeRequests.Select(MapRequest).ToList(),
            ActiveWork = activeWork.Select(MapWork).ToList(),
            RecentActivity = activity.Select(a => new ActivityItemDto
            {
                Action = a.Action,
                Details = a.Details,
                TimestampUtc = a.TimestampUtc
            }).ToList()
        };
    }

    private static DashboardWorkDto MapWork(ServiceRequest request)
    {
        var assignedBid = request.Bids.FirstOrDefault(b => b.Id == request.AssignedBidId);
        return new DashboardWorkDto
        {
            Id = request.Id,
            Title = request.Title,
            Area = request.Location?.AreaName ?? string.Empty,
            Category = request.Category?.Name ?? string.Empty,
            Requester = request.Requester?.FullName ?? "Requester",
            Credits = assignedBid?.CreditAmount ?? request.CreditBudget,
            Status = request.Status.ToString()
        };
    }

    private static DashboardRequestDto MapRequest(ServiceRequest request) => new()
    {
        Id = request.Id,
        Title = request.Title,
        Area = request.Location?.AreaName ?? string.Empty,
        Category = request.Category?.Name ?? string.Empty,
        CreditBudget = request.CreditBudget,
        BidCount = request.Bids.Count,
        Status = request.Status.ToString()
    };
}
