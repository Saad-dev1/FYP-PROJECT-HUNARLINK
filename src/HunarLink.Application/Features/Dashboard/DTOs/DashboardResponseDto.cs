namespace HunarLink.Application.Features.Dashboard.DTOs;

/// <summary>
/// Everything the Dashboard screen (wireframe w-dashboard) needs in a single
/// round-trip: the credit tile, the four stat tiles, the balance-trend
/// sparkline, the "My active requests" list, and the recent-activity feed.
/// Role-aware — the same shape serves both a Requester and a Provider; the
/// frontend labels the stats from <see cref="Role"/>.
/// </summary>
public class DashboardResponseDto
{
    /// <summary>"Requester" | "Provider" | "Admin" — drives the stat labels shown on the client.</summary>
    public string Role { get; set; } = string.Empty;

    public decimal CreditBalance { get; set; }

    public DashboardStatsDto Stats { get; set; } = new();

    /// <summary>Running credit balance over the recent transactions, oldest→newest, for the trend line. Empty when there's no history yet.</summary>
    public List<decimal> BalanceTrend { get; set; } = new();

    public List<DashboardRequestDto> ActiveRequests { get; set; } = new();

    public List<ActivityItemDto> RecentActivity { get; set; } = new();
}

public class DashboardStatsDto
{
    public decimal CreditBalance { get; set; }

    /// <summary>Requester: their open requests. Provider: open requests they could still bid on.</summary>
    public int OpenCount { get; set; }

    /// <summary>Requests currently Assigned or In progress that involve this user.</summary>
    public int ActiveJobs { get; set; }

    /// <summary>Average received rating (1–5), rounded to one decimal, or null when unrated.</summary>
    public double? Rating { get; set; }

    public int RatingCount { get; set; }
}

/// <summary>One row in the Dashboard "My active requests" (requester) / active work (provider) list.</summary>
public class DashboardRequestDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public decimal CreditBudget { get; set; }

    public int BidCount { get; set; }

    /// <summary>"Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled".</summary>
    public string Status { get; set; } = string.Empty;
}

public class ActivityItemDto
{
    public string Action { get; set; } = string.Empty;

    public string? Details { get; set; }

    public DateTime TimestampUtc { get; set; }
}
