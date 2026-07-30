using HunarLink.Domain.Common;
using HunarLink.Domain.Enums;

namespace HunarLink.Domain.Entities;

/// <summary>Immutable, append-only record of a single credit movement (FR-8). Read-only to end users (UC-9).</summary>
public class CreditTransaction : BaseEntity
{
    public Guid WalletId { get; set; }
    public Wallet? Wallet { get; set; }

    public CreditTransactionType Type { get; set; }

    public decimal Amount { get; set; }

    public Guid? RelatedServiceRequestId { get; set; }
    public ServiceRequest? RelatedServiceRequest { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    public string? Description { get; set; }
}
