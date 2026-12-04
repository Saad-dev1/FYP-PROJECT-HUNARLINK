namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>
/// The Post Request form (FR-3, wireframe w-post): category, area, title,
/// description and a credit budget. The requester is taken from the JWT, not
/// the body, and the request is always created Open — status transitions
/// happen through the assignment workflow, never on create.
/// </summary>
public class CreateRequestDto
{
    public Guid CategoryId { get; set; }

    public Guid LocationId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Credits the requester is willing to spend. Held, not spent, until a bid
    /// is assigned (FR-7) — the wireframe's "credits are held, not spent yet"
    /// escrow banner.
    /// </summary>
    public decimal CreditBudget { get; set; }

    /// <summary>"Physical" (on site at the chosen area) or "Digital" (done remotely).</summary>
    public string ServiceMode { get; set; } = "Physical";
}
