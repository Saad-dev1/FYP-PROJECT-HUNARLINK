using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>Chat messages between a requester and a provider about one request.</summary>
public interface IChatRepository
{
    /// <summary>Every message in conversations the user takes part in (as the requester or the provider), with the request, requester and provider loaded.</summary>
    Task<IReadOnlyList<ChatMessage>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>One conversation's messages, oldest first. Tracked, so they can be marked read.</summary>
    Task<IReadOnlyList<ChatMessage>> GetThreadAsync(Guid requestId, Guid providerId, CancellationToken cancellationToken = default);

    void Add(ChatMessage message);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
