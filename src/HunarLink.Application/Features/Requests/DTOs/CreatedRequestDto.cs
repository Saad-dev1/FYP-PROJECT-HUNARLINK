namespace HunarLink.Application.Features.Requests.DTOs;

/// <summary>
/// Minimal echo of a freshly posted request — enough for the client to route
/// straight to its detail/bids screen after publishing.
/// </summary>
public class CreatedRequestDto
{
    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;
}
