namespace HunarLink.Application.Features.Explore.DTOs;

/// <summary>
/// Options for the Explore filter panel, drawn from the admin-managed
/// predefined lists (SRS 10.2): the areas and categories the user can filter
/// by. No live geolocation — areas are a fixed demo list (SRS 10.1).
/// </summary>
public class ExploreFiltersDto
{
    public List<CategoryOptionDto> Categories { get; set; } = new();

    public List<LocationOptionDto> Locations { get; set; } = new();
}

public class CategoryOptionDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;
}

public class LocationOptionDto
{
    public Guid Id { get; set; }

    public string AreaName { get; set; } = string.Empty;

    public string? City { get; set; }
}
