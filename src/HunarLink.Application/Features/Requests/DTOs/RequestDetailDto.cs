namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>
/// The Request Detail &amp; Bids screen (wireframe w-bids): the request's own
/// details plus every bid placed on it, each carrying a small reputation
/// summary so the requester can compare providers at a glance and assign one.
/// </summary>
public class RequestDetailDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    public decimal CreditBudget { get; set; }

    /// <summary>Who posted the request.</summary>
    public string RequesterName { get; set; } = string.Empty;

    /// <summary>"Physical" or "Digital".</summary>
    public string ServiceMode { get; set; } = "Physical";

    /// <summary>"Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled".</summary>
    public string Status { get; set; } = string.Empty;

    public Guid? AssignedBidId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// True only for the request's owner while it's still Open — drives whether
    /// the "Assign this bid" controls render. A provider viewing their own bid
    /// gets the same screen read-only.
    /// </summary>
    public bool CanAssign { get; set; }

    /// <summary>True when the caller posted this request (drives the "Track job" link once it's assigned).</summary>
    public bool IsOwner { get; set; }

    /// <summary>True for the owner while the request is still Open (an assigned job is cancelled from Job Tracking).</summary>
    public bool CanCancel { get; set; }

    public List<BidSummaryDto> Bids { get; set; } = new();
}

/// <summary>One bid card on the Request Detail screen.</summary>
public class BidSummaryDto
{
    public Guid Id { get; set; }

    public Guid ProviderId { get; set; }

    public string ProviderName { get; set; } = string.Empty;

    public decimal CreditAmount { get; set; }

    public string? Message { get; set; }

    /// <summary>Part of CreditAmount kept by the provider if they arrive and the job does not go ahead.</summary>
    public decimal VisitCharge { get; set; }

    /// <summary>"Submitted" | "Accepted" | "Rejected" | "Withdrawn".</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Average rating the provider has received (1–5), or null when unrated.</summary>
    public double? ProviderRating { get; set; }

    public int ProviderRatingCount { get; set; }

    /// <summary>Number of jobs this provider has completed on the platform.</summary>
    public int ProviderCompletedJobs { get; set; }

    /// <summary>
    /// The single best-value bid among the open bids (lowest credit amount,
    /// tie-broken by the higher-rated provider) — the wireframe's "Best value"
    /// badge. At most one bid has this set to true.
    /// </summary>
    public bool IsBestValue { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
