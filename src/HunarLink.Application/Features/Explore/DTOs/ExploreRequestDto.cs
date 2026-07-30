namespace HunarLink.Application.Features.Explore.DTOs;

/// <summary>
/// One open request card on the Explore screen (wireframe w-explore): title,
/// a short description, its area/category chips, the credit budget coin, and
/// how many bids it already has.
/// </summary>
public class ExploreRequestDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public Guid CategoryId { get; set; }

    public string Category { get; set; } = string.Empty;

    public Guid LocationId { get; set; }

    public string Area { get; set; } = string.Empty;

    public decimal CreditBudget { get; set; }

    public int BidCount { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
