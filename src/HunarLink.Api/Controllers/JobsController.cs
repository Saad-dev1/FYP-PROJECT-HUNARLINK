using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Jobs.DTOs;
using HunarLink.Application.Features.Jobs.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

[ApiController]
[Route("api/jobs")]
[Authorize]
public class JobsController : ControllerBase
{
    private readonly IJobsService _jobsService;

    public JobsController(IJobsService jobsService)
    {
        _jobsService = jobsService;
    }

    /// <summary>The caller's Active / Bids sent / Completed work (SRS FR-4/FR-6, wireframe w-myjobs).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<MyJobsDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _jobsService.GetMyJobsAsync(User.GetUserId(), User.GetRole(), cancellationToken);

        return Ok(ApiResponse<MyJobsDto>.SuccessResponse(result));
    }

    /// <summary>Withdraws one of the caller's still-open bids (My Jobs "Bids sent" → Withdraw).</summary>
    [HttpPost("bids/{bidId:guid}/withdraw")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Withdraw(Guid bidId, CancellationToken cancellationToken)
    {
        await _jobsService.WithdrawBidAsync(bidId, User.GetUserId(), cancellationToken);

        return Ok(ApiResponse<object>.SuccessResponse(new { }, "Bid withdrawn."));
    }
}
