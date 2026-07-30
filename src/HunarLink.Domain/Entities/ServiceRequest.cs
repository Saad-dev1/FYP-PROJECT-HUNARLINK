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

    public ICollection<Bid> Bids { get; set; } = new List<Bid>();
    public ICollection<Rating> Ratings { get; set; } = new List<Rating>();
}
