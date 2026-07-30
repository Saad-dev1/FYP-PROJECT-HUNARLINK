namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>
/// The predefined categories and areas that populate the Post Request form's
/// two dropdowns (SRS 10.2: "Skill categories and locations are pre-defined by
/// the administrator"). Kept feature-local rather than shared with Explore so
/// the two features stay independently changeable.
/// </summary>
public class RequestFormOptionsDto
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
