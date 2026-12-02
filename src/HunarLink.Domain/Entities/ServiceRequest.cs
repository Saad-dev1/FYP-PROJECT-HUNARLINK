using HunarLink.Domain.Common;
using HunarLink.Domain.Enums;

namespace HunarLink.Domain.Entities;

/// <summary>Represents a posted service request (FR-3), the entry point for the exchange workflow.</summary>
public class ServiceRequest : BaseEntity
{
    public Guid RequesterId { get; set; }
    public User? Requester { get; set; }

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public Guid LocationId { get; set; }
    public Location? Location { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Credits the requester is willing to spend, set when the request is
    /// posted (wireframe w-post "Credit budget"). Held, not spent, until a bid
    /// is assigned (FR-7). Shown as the gold coin on the Dashboard and Explore
    /// cards.
    /// </summary>
    public decimal CreditBudget { get; set; }

    public ServiceRequestStatus Status { get; set; } = ServiceRequestStatus.Open;

    public Guid? AssignedBidId { get; set; }
    public Bid? AssignedBid { get; set; }

    // ---- Job-tracking timeline (FR-6 / UC-7) ----
    // Status stays Assigned → InProgress → Completed; "awaiting confirmation"
    // is InProgress with CompletionRequestedAtUtc set, so the enum keeps its
    // strict three-step order.

    /// <summary>When the requester assigned the winning bid.</summary>
    public DateTime? AssignedAtUtc { get; set; }

    /// <summary>When the provider started work (Assigned → InProgress).</summary>
    public DateTime? StartedAtUtc { get; set; }

    /// <summary>When the provider marked the work done, awaiting the requester's confirmation.</summary>
    public DateTime? CompletionRequestedAtUtc { get; set; }

    /// <summary>When the requester confirmed completion and the credits were released.</summary>
    public DateTime? CompletedAtUtc { get; set; }

    // ---- Cancellation (Status = Cancelled) ----

    /// <summary>When the request or job was cancelled.</summary>
    public DateTime? CancelledAtUtc { get; set; }

    /// <summary>Who cancelled it: the requester, or the assigned provider backing out.</summary>
    public Guid? CancelledByUserId { get; set; }

    /// <summary>Optional reason the canceller gave.</summary>
    public string? CancellationReason { get; set; }

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
