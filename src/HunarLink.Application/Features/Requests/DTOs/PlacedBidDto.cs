namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>The result of placing a bid (SRS FR-4) — enough for the client to confirm and route on.</summary>
public class PlacedBidDto
{
    public Guid Id { get; set; }

    public decimal CreditAmount { get; set; }

    /// <summary>"Submitted" on creation; matches Domain.Enums.BidStatus names.</summary>
    public string Status { get; set; } = string.Empty;
}
