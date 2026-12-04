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

    /// <summary>"Physical" or "Digital".</summary>
    public string ServiceMode { get; set; } = "Physical";

    public int BidCount { get; set; }

    /// <summary>Who posted the request.</summary>
    public string RequesterName { get; set; } = string.Empty;

    /// <summary>The caller's own bid on this request, if they already placed one (one bid per request).</summary>
    public decimal? MyBidAmount { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
