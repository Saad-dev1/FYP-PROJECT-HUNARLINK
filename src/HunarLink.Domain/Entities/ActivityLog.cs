using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>Records a significant action for admin review and auditability (FR-10).</summary>
public class ActivityLog : BaseEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? Details { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;
}
