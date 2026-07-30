namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>Body of POST /api/requests/{id}/assign — the bid the requester chose.</summary>
public class AssignBidRequestDto
{
    public Guid BidId { get; set; }
}
