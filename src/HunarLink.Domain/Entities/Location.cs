using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>
/// Predefined demo area used for location filtering (FR-12). No live
/// geolocation is used, per the SRS constraint (10.1).
/// </summary>
public class Location : BaseEntity
{
    public string AreaName { get; set; } = string.Empty;

    public string? City { get; set; }
}
