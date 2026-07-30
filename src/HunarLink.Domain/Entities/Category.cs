using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>Predefined skill/service category (e.g. "Home Repair", "Tutoring").</summary>
public class Category : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}
