using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Dashboard.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Shared.Constants;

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

    public async Task<DashboardResponseDto> GetDashboardAsync(Guid userId, string role, CancellationToken cancellationToken = default)
    {
        var isProvider = string.Equals(role, RoleConstants.Provider, StringComparison.OrdinalIgnoreCase);

        var balance = await _walletRepository.GetBalanceAsync(userId, cancellationToken);
        var (average, ratingCount) = await _ratingRepository.GetReceivedSummaryAsync(userId, cancellationToken);
        var activity = await _activityLogRepository.GetRecentForUserAsync(userId, RecentActivityCount, cancellationToken);
        var transactions = await _walletRepository.GetRecentTransactionsAsync(userId, TrendTransactionCount, cancellationToken);

        IReadOnlyList<ServiceRequest> activeRequests;
        int openCount;

        if (isProvider)
        {
            activeRequests = await _serviceRequestRepository.GetActiveByProviderAsync(userId, cancellationToken);
            openCount = await _serviceRequestRepository.CountOpenOpportunitiesForProviderAsync(userId, cancellationToken);
        }
        else
        {
            activeRequests = await _serviceRequestRepository.GetActiveByRequesterAsync(userId, cancellationToken);
            openCount = activeRequests.Count(r => r.Status == ServiceRequestStatus.Open);
        }

        var activeJobs = activeRequests.Count(r =>
            r.Status is ServiceRequestStatus.Assigned or ServiceRequestStatus.InProgress);

        return new DashboardResponseDto
        {
            Role = role,
            CreditBalance = balance,
            Stats = new DashboardStatsDto
            {
                CreditBalance = balance,
                OpenCount = openCount,
                ActiveJobs = activeJobs,
                Rating = average.HasValue ? Math.Round(average.Value, 1) : null,
                RatingCount = ratingCount
            },
            BalanceTrend = BuildBalanceTrend(transactions, balance),
            ActiveRequests = activeRequests.Select(MapRequest).ToList(),
            RecentActivity = activity.Select(a => new ActivityItemDto
            {
                Action = a.Action,
                Details = a.Details,
                TimestampUtc = a.TimestampUtc
            }).ToList()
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

    /// <summary>
    /// Reconstructs the running balance across recent transactions (oldest →
    /// newest) so the client can draw a trend line. Works backwards from the
    /// current balance so the last point always equals what's shown in the
    /// credit tile.
    /// </summary>
    private static List<decimal> BuildBalanceTrend(IReadOnlyList<CreditTransaction> transactions, decimal currentBalance)
    {
        if (transactions.Count == 0)
        {
            return new List<decimal>();
        }

        var ordered = transactions.OrderBy(t => t.TimestampUtc).ToList();
        var totalDelta = ordered.Sum(SignedAmount);

        var running = currentBalance - totalDelta;
        var points = new List<decimal>(ordered.Count + 1) { running };
        foreach (var transaction in ordered)
        {
            running += SignedAmount(transaction);
            points.Add(running);
        }

        return points;
    }

    private static decimal SignedAmount(CreditTransaction transaction) => transaction.Type switch
    {
        CreditTransactionType.Spend or CreditTransactionType.TransferOut => -transaction.Amount,
        _ => transaction.Amount
    };
}
