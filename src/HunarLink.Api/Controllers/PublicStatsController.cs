using HunarLink.Application.Features.PublicStats.DTOs;
using HunarLink.Application.Features.PublicStats.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>Aggregate platform numbers for the public landing page. Anonymous, read-only, no personal data.</summary>
[ApiController]
[Route("api/public/stats")]
[AllowAnonymous]
public class PublicStatsController : ControllerBase
{
    private readonly IPublicStatsService _publicStatsService;

    public PublicStatsController(IPublicStatsService publicStatsService)
    {
        _publicStatsService = publicStatsService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PlatformStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _publicStatsService.GetAsync(cancellationToken);
        return Ok(ApiResponse<PlatformStatsDto>.SuccessResponse(result));
    }
}
