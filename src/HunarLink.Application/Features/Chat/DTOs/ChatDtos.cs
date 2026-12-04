namespace HunarLink.Application.Features.Chat.DTOs;

/// <summary>One row in the Messages list: a conversation about one request with one other person.</summary>
public class ConversationDto
{
    public Guid RequestId { get; set; }
    public Guid ProviderId { get; set; }
    public string RequestTitle { get; set; } = string.Empty;

    /// <summary>The other person's name.</summary>
    public string OtherName { get; set; } = string.Empty;

    /// <summary>"Requester" or "Provider": the caller's side of this conversation.</summary>
    public string MyRole { get; set; } = string.Empty;

    public string LastMessage { get; set; } = string.Empty;
    public DateTime LastAtUtc { get; set; }
    public int UnreadCount { get; set; }
}

/// <summary>An open conversation with its messages.</summary>
public class ChatThreadDto
{
    public Guid RequestId { get; set; }
    public Guid ProviderId { get; set; }
    public string RequestTitle { get; set; } = string.Empty;

    /// <summary>"Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled".</summary>
    public string RequestStatus { get; set; } = string.Empty;

    public string OtherName { get; set; } = string.Empty;
    public string MyRole { get; set; } = string.Empty;
    public List<ChatMessageDto> Messages { get; set; } = new();
}

public class ChatMessageDto
{
    public Guid Id { get; set; }
    public string Body { get; set; } = string.Empty;

    /// <summary>Optional photo as a data URL.</summary>
    public string? ImageDataUrl { get; set; }

    public bool IsMine { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Body of POST /api/chats/{requestId}/{providerId}.</summary>
public class SendMessageDto
{
    /// <summary>The text; may be empty when a photo is attached.</summary>
    public string Body { get; set; } = string.Empty;

    /// <summary>Optional photo as a data URL (data:image/jpeg;base64,...), resized in the browser.</summary>
    public string? ImageDataUrl { get; set; }
}
