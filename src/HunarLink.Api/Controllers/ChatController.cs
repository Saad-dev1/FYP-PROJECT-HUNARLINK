using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Chat.DTOs;
using HunarLink.Application.Features.Chat.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>Requester-provider chat about a request.</summary>
[ApiController]
[Route("api/chats")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatService _chatService;

    public ChatController(IChatService chatService)
    {
        _chatService = chatService;
    }

    /// <summary>The caller's conversations, most recent first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<ConversationDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var result = await _chatService.GetConversationsAsync(User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<List<ConversationDto>>.SuccessResponse(result));
    }

    /// <summary>A conversation with a given provider (the requester's view, or the provider's own).</summary>
    [HttpGet("{requestId:guid}/{providerId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ChatThreadDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Thread(Guid requestId, Guid providerId, CancellationToken cancellationToken)
    {
        var result = await _chatService.GetThreadAsync(requestId, providerId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<ChatThreadDto>.SuccessResponse(result));
    }

    /// <summary>A conversation where the caller is the provider (e.g. asking the requester before bidding).</summary>
    [HttpGet("{requestId:guid}/me")]
    [ProducesResponseType(typeof(ApiResponse<ChatThreadDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MyThread(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _chatService.GetThreadAsync(requestId, null, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<ChatThreadDto>.SuccessResponse(result));
    }

    [HttpPost("{requestId:guid}/{providerId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ChatMessageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Send(Guid requestId, Guid providerId, [FromBody] SendMessageDto body, CancellationToken cancellationToken)
    {
        var result = await _chatService.SendAsync(requestId, providerId, User.GetUserId(), body, cancellationToken);
        return Ok(ApiResponse<ChatMessageDto>.SuccessResponse(result));
    }

    [HttpPost("{requestId:guid}/me")]
    [ProducesResponseType(typeof(ApiResponse<ChatMessageDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendAsProvider(Guid requestId, [FromBody] SendMessageDto body, CancellationToken cancellationToken)
    {
        var result = await _chatService.SendAsync(requestId, null, User.GetUserId(), body, cancellationToken);
        return Ok(ApiResponse<ChatMessageDto>.SuccessResponse(result));
    }
}
