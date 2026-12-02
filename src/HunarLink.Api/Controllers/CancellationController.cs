using FluentValidation;
using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Cancellation.DTOs;
using HunarLink.Application.Features.Cancellation.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>Cancel a request or job and return any held credits to the requester (SRS FR-7).</summary>
[ApiController]
[Route("api/requests/{requestId:guid}/cancel")]
[Authorize]
public class CancellationController : ControllerBase
{
    private readonly ICancellationService _cancellationService;
    private readonly IValidator<CancelRequestDto> _validator;

    public CancellationController(ICancellationService cancellationService, IValidator<CancelRequestDto> validator)
    {
        _cancellationService = cancellationService;
        _validator = validator;
    }

    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<CancelResultDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(Guid requestId, [FromBody] CancelRequestDto? request, CancellationToken cancellationToken)
    {
        request ??= new CancelRequestDto();
        await _validator.ValidateAndThrowAsync(request, cancellationToken);

        var result = await _cancellationService.CancelAsync(requestId, User.GetUserId(), request, cancellationToken);

        var message = result.RefundedCredits > 0
            ? $"Cancelled. {result.RefundedCredits:0.##} credits were returned to the requester."
            : "Request cancelled.";
        return Ok(ApiResponse<CancelResultDto>.SuccessResponse(result, message));
    }
}
