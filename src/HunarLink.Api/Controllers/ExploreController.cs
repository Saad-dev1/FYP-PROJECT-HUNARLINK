using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Explore.DTOs;
using HunarLink.Application.Features.Explore.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

[ApiController]
[Route("api/explore")]
[Authorize]
public class ExploreController : ControllerBase
{
    private readonly IExploreService _exploreService;

    public ExploreController(IExploreService exploreService)
    {
        _exploreService = exploreService;
    }

    /// <summary>Filter options (categories + areas) for the Explore panel (SRS 10.2).</summary>
    [HttpGet("filters")]
    [ProducesResponseType(typeof(ApiResponse<ExploreFiltersDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetFilters(CancellationToken cancellationToken)
    {
        var result = await _exploreService.GetFiltersAsync(cancellationToken);

        return Ok(ApiResponse<ExploreFiltersDto>.SuccessResponse(result));
    }

    /// <summary>Open requests matching the given filters, excluding the caller's own (SRS FR-4, wireframe w-explore).</summary>
    [HttpGet("requests")]
    [ProducesResponseType(typeof(ApiResponse<List<ExploreRequestDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetRequests(
        [FromQuery] Guid? locationId,
        [FromQuery] Guid? categoryId,
        [FromQuery] decimal? maxCredits,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var result = await _exploreService.GetOpenRequestsAsync(
            User.GetUserId(), locationId, categoryId, maxCredits, search, cancellationToken);

        return Ok(ApiResponse<List<ExploreRequestDto>>.SuccessResponse(result));
    }
}
