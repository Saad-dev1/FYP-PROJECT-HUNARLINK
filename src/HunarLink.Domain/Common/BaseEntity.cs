namespace HunarLink.Domain.Common;

/// <summary>
/// Base class for all domain entities. Provides a strongly-typed identity
/// and audit timestamps so every table gets consistent tracking without
/// repeating the same four properties in every entity.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }
}
