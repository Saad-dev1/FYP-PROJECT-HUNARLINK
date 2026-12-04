using HunarLink.Domain.Common;
using HunarLink.Domain.Enums;

namespace HunarLink.Domain.Entities;

/// <summary>A provider's offer against an open ServiceRequest (FR-4). A provider may not bid twice on the same request.</summary>
public class Bid : BaseEntity
{
    public Guid ServiceRequestId { get; set; }
    public ServiceRequest? ServiceRequest { get; set; }

    public Guid ProviderId { get; set; }
    public User? Provider { get; set; }

    public decimal CreditAmount { get; set; }

    public string? Message { get; set; }

    /// <summary>
    /// Part of CreditAmount the provider keeps if they arrive (arrival code
    /// entered) and the job then does not go ahead: a rejected revised quote,
    /// or either side cancelling after the visit. Zero for digital jobs.
    /// </summary>
    public decimal VisitCharge { get; set; }

    public BidStatus Status { get; set; } = BidStatus.Submitted;
}
