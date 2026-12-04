using HunarLink.Application.Features.Chat.DTOs;

namespace HunarLink.Application.Features.Chat.Services;

/// <summary>
/// Requester-provider chat about a request, so a provider can ask questions
/// (or ask for photos) before bidding and both sides can coordinate the job.
/// A conversation is identified by (requestId, providerId).
/// </summary>
public interface IChatService
{
    Task<List<ConversationDto>> GetConversationsAsync(Guid currentUserId, CancellationToken cancellationToken = default);

    /// <summary>Opens a conversation and marks the other side's messages read. <paramref name="providerId"/> null means the caller is the provider.</summary>
    Task<ChatThreadDto> GetThreadAsync(Guid requestId, Guid? providerId, Guid currentUserId, CancellationToken cancellationToken = default);

    Task<ChatMessageDto> SendAsync(Guid requestId, Guid? providerId, Guid currentUserId, SendMessageDto body, CancellationToken cancellationToken = default);
}
