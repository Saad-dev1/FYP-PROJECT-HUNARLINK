namespace HunarLink.Application.Features.Dashboard.DTOs;

/// <summary>
/// Everything the Dashboard screen (wireframe w-dashboard) needs in a single
/// round-trip: the credit tile, the four stat tiles, the balance-trend
/// sparkline, the "My active requests" list, and the recent-activity feed.
/// Every member both requests and provides services, so the dashboard shows
/// both sides at once: "My requests" and "My work".
/// </summary>
public class DashboardResponseDto
{
    public decimal CreditBalance { get; set; }

    public DashboardStatsDto Stats { get; set; } = new();

    /// <summary>Running credit balance over the recent transactions, oldest→newest, for the trend line. Empty when there's no history yet.</summary>
    public List<decimal> BalanceTrend { get; set; } = new();

    /// <summary>Requests this user posted that are still active (Open / Assigned / InProgress).</summary>
    public List<DashboardRequestDto> ActiveRequests { get; set; } = new();

    /// <summary>Jobs assigned to this user as the provider that are still active (Assigned / InProgress).</summary>
    public List<DashboardWorkDto> ActiveWork { get; set; } = new();

    public List<ActivityItemDto> RecentActivity { get; set; } = new();
}

public class DashboardStatsDto
{
    public decimal CreditBalance { get; set; }

    /// <summary>Requests this user posted that are still Open.</summary>
    public int OpenCount { get; set; }

    /// <summary>Open requests this user could still bid on (not their own, not already bid on).</summary>
    public int OpportunityCount { get; set; }

    /// <summary>Jobs currently Assigned or In progress on either side: posted by the user or assigned to them.</summary>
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

/// <summary>One row in the Dashboard "My work" list: a job assigned to this user as provider.</summary>
public class DashboardWorkDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    /// <summary>The requester who posted the job.</summary>
    public string Requester { get; set; } = string.Empty;

    /// <summary>Credits agreed on the accepted bid.</summary>
    public decimal Credits { get; set; }

    /// <summary>"Assigned" | "InProgress".</summary>
    public string Status { get; set; } = string.Empty;
}

public class ActivityItemDto
{
    public string Action { get; set; } = string.Empty;

    public string? Details { get; set; }

    public DateTime TimestampUtc { get; set; }
}
