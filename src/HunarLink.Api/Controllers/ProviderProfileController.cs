using HunarLink.Application.Features.ProviderProfile.DTOs;
using HunarLink.Application.Features.ProviderProfile.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

[ApiController]
[Route("api/providers")]
[Authorize]
public class ProviderProfileController : ControllerBase
{
    private readonly IProviderProfileService _providerProfileService;

    public ProviderProfileController(IProviderProfileService providerProfileService)
    {
        _providerProfileService = providerProfileService;
    }

    /// <summary>Reputation, skills and reviews for a provider (SRS FR-2/FR-9, wireframe w-provider).</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ApiResponse<ProviderProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Get(Guid id, CancellationToken cancellationToken)
    {
        var result = await _providerProfileService.GetProfileAsync(id, cancellationToken);

        return Ok(ApiResponse<ProviderProfileDto>.SuccessResponse(result));
    }
}
