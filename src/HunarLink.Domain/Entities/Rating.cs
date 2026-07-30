using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>Stores post-completion feedback (FR-9). Submitted once per completed job, per party (UC-10).</summary>
public class Rating : BaseEntity
{
    public Guid ServiceRequestId { get; set; }
    public ServiceRequest? ServiceRequest { get; set; }

    public Guid RaterId { get; set; }
    public User? Rater { get; set; }

    public Guid RateeId { get; set; }
    public User? Ratee { get; set; }

    /// <summary>1–5 star score.</summary>
    public int Score { get; set; }

    public string? Comment { get; set; }
}
