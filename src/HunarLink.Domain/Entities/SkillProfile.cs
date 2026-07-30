using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>A single skill entry on a provider's profile (FR-2).</summary>
public class SkillProfile : BaseEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }

    public string Description { get; set; } = string.Empty;
}
