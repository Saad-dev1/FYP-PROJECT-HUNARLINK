using FluentValidation;
using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Ratings.DTOs;
using HunarLink.Application.Features.Ratings.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>Rate &amp; Review after a completed job (SRS FR-9, UC-10, wireframe w-rate).</summary>
[ApiController]
[Route("api/jobs/{requestId:guid}/rating")]
[Authorize]
public class RatingsController : ControllerBase
{
    private readonly IRatingService _ratingService;
    private readonly IValidator<SubmitRatingDto> _validator;

    public RatingsController(IRatingService ratingService, IValidator<SubmitRatingDto> validator)
    {
        _ratingService = ratingService;
        _validator = validator;
    }

    /// <summary>Who the caller would be rating, and whether they still can.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<RatingContextDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid requestId, CancellationToken cancellationToken)
    {
        var result = await _ratingService.GetContextAsync(requestId, User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<RatingContextDto>.SuccessResponse(result));
    }

    /// <summary>Submits the caller's rating of the other party. Once per party per job.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RatingContextDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Submit(Guid requestId, [FromBody] SubmitRatingDto request, CancellationToken cancellationToken)
    {
        await _validator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await _ratingService.SubmitAsync(requestId, User.GetUserId(), request, cancellationToken);
        return Ok(ApiResponse<RatingContextDto>.SuccessResponse(result, "Thanks for your feedback."));
    }
}
