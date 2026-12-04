using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>
/// One chat message about a request. A conversation is the pair
/// (ServiceRequestId, ProviderId): the requester talking to one provider
/// about one request, before or after a bid is assigned.
/// </summary>
public class ChatMessage : BaseEntity
{
    public Guid ServiceRequestId { get; set; }
    public ServiceRequest? ServiceRequest { get; set; }

    /// <summary>The provider side of the conversation (the requester is the request's owner).</summary>
    public Guid ProviderId { get; set; }
    public User? Provider { get; set; }

    public Guid SenderId { get; set; }
    public User? Sender { get; set; }

    public string Body { get; set; } = string.Empty;

    /// <summary>Optional photo, stored as a data URL (resized in the browser before upload). Lets a requester show the problem before anyone travels.</summary>
    public string? ImageDataUrl { get; set; }

    /// <summary>When the other party opened the conversation after this was sent.</summary>
    public DateTime? ReadAtUtc { get; set; }
}
