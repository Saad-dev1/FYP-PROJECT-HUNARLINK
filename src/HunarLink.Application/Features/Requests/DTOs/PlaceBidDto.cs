namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>
/// Body of POST /api/requests/{id}/bids — a provider's offer against an open
/// request (SRS FR-4, UC-5, wireframe w-placebid). The message is optional; the
/// credit amount is what the requester will hold if this bid is assigned.
/// </summary>
public class PlaceBidDto
{
    public decimal CreditAmount { get; set; }

    public string? Message { get; set; }

    /// <summary>Physical jobs only: part of CreditAmount kept if you arrive and the job does not go ahead. Ignored for digital jobs.</summary>
    public decimal VisitCharge { get; set; }
}
