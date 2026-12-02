using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Tracking.DTOs;
using HunarLink.Application.Features.Tracking.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>Job Tracking / completion workflow (SRS FR-6, UC-7, wireframe w-track).</summary>
[ApiController]
[Route("api/jobs/{requestId:guid}")]
[Authorize]
public class TrackingController : ControllerBase
{
    private readonly ITrackingService _trackingService;

    public TrackingController(ITrackingService trackingService)
    {
        _trackingService = trackingService;
    }

    /// <summary>The job's timeline and the caller's available next action.</summary>
    [HttpGet("tracking")]
    [ProducesResponseType(typeof(ApiResponse<JobTrackingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _trackingService.GetAsync(requestId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<JobTrackingDto>.SuccessResponse(result));
    }

    /// <summary>Provider: Assigned to In progress.</summary>
    [HttpPost("start")]
    [ProducesResponseType(typeof(ApiResponse<JobTrackingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Start(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _trackingService.StartAsync(requestId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<JobTrackingDto>.SuccessResponse(result, "Job started."));
    }

    /// <summary>Provider: marks the work done, awaiting the requester's confirmation.</summary>
    [HttpPost("mark-complete")]
    [ProducesResponseType(typeof(ApiResponse<JobTrackingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> MarkComplete(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _trackingService.MarkCompleteAsync(requestId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<JobTrackingDto>.SuccessResponse(result, "Marked complete. Waiting for confirmation."));
    }

    /// <summary>Requester: confirms completion and releases the escrowed credits to the provider.</summary>
    [HttpPost("confirm")]
    [ProducesResponseType(typeof(ApiResponse<JobTrackingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _trackingService.ConfirmCompletionAsync(requestId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<JobTrackingDto>.SuccessResponse(result, "Completion confirmed. Credits released."));
    }
}
