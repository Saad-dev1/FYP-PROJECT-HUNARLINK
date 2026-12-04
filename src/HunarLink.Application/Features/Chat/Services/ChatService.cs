using HunarLink.Application.Common.Interfaces;
using HunarLink.Application.Features.Chat.DTOs;
using HunarLink.Domain.Entities;
using HunarLink.Shared.Exceptions;

namespace HunarLink.Application.Features.Chat.Services;

public class ChatService : IChatService
{
    public const int MaxMessageLength = 1000;

    /// <summary>About 1.5 MB of image after base64; the browser resizes photos to well under this.</summary>
    public const int MaxImageDataUrlLength = 2_000_000;

    private readonly IChatRepository _chatRepository;
    private readonly IServiceRequestRepository _serviceRequestRepository;
    private readonly IUserRepository _userRepository;

    public ChatService(
        IChatRepository chatRepository,
        IServiceRequestRepository serviceRequestRepository,
        IUserRepository userRepository)
    {
        _chatRepository = chatRepository;
        _serviceRequestRepository = serviceRequestRepository;
        _userRepository = userRepository;
    }

    public async Task<List<ConversationDto>> GetConversationsAsync(Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var messages = await _chatRepository.GetForUserAsync(currentUserId, cancellationToken);

        return messages
            .GroupBy(m => new { m.ServiceRequestId, m.ProviderId })
            .Select(g =>
            {
                var last = g.Last();
                var request = last.ServiceRequest;
                var isProvider = g.Key.ProviderId == currentUserId;
                return new ConversationDto
                {
                    RequestId = g.Key.ServiceRequestId,
                    ProviderId = g.Key.ProviderId,
                    RequestTitle = request?.Title ?? "Request",
                    OtherName = isProvider
                        ? request?.Requester?.FullName ?? "Requester"
                        : last.Provider?.FullName ?? "Provider",
                    MyRole = isProvider ? "Provider" : "Requester",
                    LastMessage = last.Body.Length > 0 ? last.Body : "📷 Photo",
                    LastAtUtc = last.CreatedAtUtc,
                    UnreadCount = g.Count(m => m.SenderId != currentUserId && m.ReadAtUtc is null)
                };
            })
            .OrderByDescending(c => c.LastAtUtc)
            .ToList();
    }

    public async Task<ChatThreadDto> GetThreadAsync(Guid requestId, Guid? providerId, Guid currentUserId, CancellationToken cancellationToken = default)
    {
        var (request, provider, messages) = await LoadConversationAsync(requestId, providerId ?? currentUserId, currentUserId, cancellationToken);

        var now = DateTime.UtcNow;
        var unread = messages.Where(m => m.SenderId != currentUserId && m.ReadAtUtc is null).ToList();
        if (unread.Count > 0)
        {
            foreach (var m in unread)
            {
                m.ReadAtUtc = now;
            }

            await _chatRepository.SaveChangesAsync(cancellationToken);
        }

        var isProvider = provider.Id == currentUserId;
        return new ChatThreadDto
        {
            RequestId = request.Id,
            ProviderId = provider.Id,
            RequestTitle = request.Title,
            RequestStatus = request.Status.ToString(),
            OtherName = isProvider ? request.Requester?.FullName ?? "Requester" : provider.FullName,
            MyRole = isProvider ? "Provider" : "Requester",
            Messages = messages.Select(m => ToDto(m, currentUserId)).ToList()
        };
    }

    public async Task<ChatMessageDto> SendAsync(Guid requestId, Guid? providerId, Guid currentUserId, SendMessageDto body, CancellationToken cancellationToken = default)
    {
        var text = (body.Body ?? string.Empty).Trim();
        var image = string.IsNullOrWhiteSpace(body.ImageDataUrl) ? null : body.ImageDataUrl.Trim();

        if (text.Length == 0 && image is null)
        {
            throw new AppException("Type a message or attach a photo first.");
        }

        if (image is not null)
        {
            // Only inline JPEG/PNG/WebP images, already resized in the browser.
            var allowed = image.StartsWith("data:image/jpeg;base64,", StringComparison.Ordinal)
                          || image.StartsWith("data:image/png;base64,", StringComparison.Ordinal)
                          || image.StartsWith("data:image/webp;base64,", StringComparison.Ordinal);
            if (!allowed)
            {
                throw new AppException("Only JPEG, PNG or WebP photos can be sent.");
            }

            if (image.Length > MaxImageDataUrlLength)
            {
                throw new AppException("That photo is too large. Try a smaller one.");
            }
        }

        if (text.Length > MaxMessageLength)
        {
            throw new AppException($"Keep messages under {MaxMessageLength} characters.");
        }

        var (request, provider, _) = await LoadConversationAsync(requestId, providerId ?? currentUserId, currentUserId, cancellationToken);

        var message = new ChatMessage
        {
            ServiceRequestId = request.Id,
            ProviderId = provider.Id,
            SenderId = currentUserId,
            Body = text,
            ImageDataUrl = image
        };
        _chatRepository.Add(message);
        await _chatRepository.SaveChangesAsync(cancellationToken);

        return ToDto(message, currentUserId);
    }

    private async Task<(ServiceRequest Request, User Provider, IReadOnlyList<ChatMessage> Messages)> LoadConversationAsync(
        Guid requestId, Guid providerId, Guid currentUserId, CancellationToken cancellationToken)
    {
        var request = await _serviceRequestRepository.GetForTrackingAsync(requestId, cancellationToken)
            ?? throw new NotFoundAppException("We couldn't find that request.");

        if (providerId == request.RequesterId)
        {
            throw new AppException("This is your own request. Open a conversation with one of the providers instead.");
        }

        var isRequester = request.RequesterId == currentUserId;
        var isProvider = providerId == currentUserId;
        if (!isRequester && !isProvider)
        {
            throw new ForbiddenAppException("You're not part of this conversation.");
        }

        var provider = await _userRepository.GetByIdAsync(providerId, cancellationToken)
            ?? throw new NotFoundAppException("We couldn't find that provider.");

        var messages = await _chatRepository.GetThreadAsync(requestId, providerId, cancellationToken);

        // A requester can message providers who bid or who already wrote to them;
        // a provider can start a conversation on any request (to ask questions
        // or for photos before bidding).
        if (isRequester && messages.Count == 0 && request.Bids.All(b => b.ProviderId != providerId))
        {
            throw new ForbiddenAppException("You can message providers who have bid on this request or written to you.");
        }

        return (request, provider, messages);
    }

    private static ChatMessageDto ToDto(ChatMessage m, Guid currentUserId) => new()
    {
        Id = m.Id,
        Body = m.Body,
        ImageDataUrl = m.ImageDataUrl,
        IsMine = m.SenderId == currentUserId,
        CreatedAtUtc = m.CreatedAtUtc
    };
}
