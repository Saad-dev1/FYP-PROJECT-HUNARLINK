namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>
/// Everything the Place Bid screen (wireframe w-placebid) needs before a
/// provider submits: the request they're bidding on, the current spread of
/// competing bids (amounts only, never identities), the provider's own standing
/// shown as trust reinforcement, and the flags that decide whether the form is
/// even offered.
/// </summary>
public class BidContextDto
{
    public Guid RequestId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Area { get; set; } = string.Empty;

    /// <summary>The requester's budget — shown so the provider can pitch against it.</summary>
    public decimal CreditBudget { get; set; }

    /// <summary>"Physical" or "Digital".</summary>
    public string ServiceMode { get; set; } = "Physical";

    /// <summary>"Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled".</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>True when the caller owns this request — you can't bid on your own job.</summary>
    public bool IsOwner { get; set; }

    /// <summary>True when the caller has already bid (one bid per provider, per request).</summary>
    public bool AlreadyBid { get; set; }

    /// <summary>
    /// False when the caller has no skill profile yet. Offering services (bidding)
    /// is a matter of having at least one listed skill (FR-2), so the client
    /// sends them to My Profile &amp; Skills to add one.
    /// </summary>
    public bool HasSkillProfile { get; set; }

    /// <summary>True only when the request is Open, the caller isn't the owner, hasn't bid yet, and has a skill profile.</summary>
    public bool CanBid { get; set; }

    /// <summary>
    /// The amounts of the still-open (Submitted) competing bids, ascending —
    /// the wireframe's "Current bids: 42 · 48 · 50" hint. Identities are
    /// deliberately omitted; only the requester sees who bid what.
    /// </summary>
    public List<decimal> CurrentBids { get; set; } = new();

    public ProviderStandingDto Standing { get; set; } = new();
}

/// <summary>The "Your standing" panel on the Place Bid screen (wireframe w-placebid).</summary>
public class ProviderStandingDto
{
    /// <summary>Average rating received (1–5), or null when unrated.</summary>
    public double? Rating { get; set; }

    public int RatingCount { get; set; }

    public int CompletedJobs { get; set; }

    public decimal Balance { get; set; }
}
