using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Dashboard.DTOs;
using HunarLink.Application.Features.Dashboard.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    /// <summary>Returns the authenticated user's role-based dashboard (SRS UC-2, wireframe w-dashboard).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<DashboardResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _dashboardService.GetDashboardAsync(User.GetUserId(), User.GetRole(), cancellationToken);

        return Ok(ApiResponse<DashboardResponseDto>.SuccessResponse(result));
    }
}

