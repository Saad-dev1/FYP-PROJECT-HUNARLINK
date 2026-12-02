using FluentValidation;
using HunarLink.Api.Extensions;
using HunarLink.Application.Features.Profile.DTOs;
using HunarLink.Application.Features.Profile.Services;
using HunarLink.Shared.Wrappers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HunarLink.Api.Controllers;

/// <summary>The member's own profile and skill profile (SRS FR-2, wireframe w-profile).</summary>
[ApiController]
[Route("api/me")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly IProfileService _profileService;
    private readonly IValidator<UpdateProfileDto> _updateValidator;
    private readonly IValidator<SaveSkillDto> _skillValidator;

    public ProfileController(
        IProfileService profileService,
        IValidator<UpdateProfileDto> updateValidator,
        IValidator<SaveSkillDto> skillValidator)
    {
        _profileService = profileService;
        _updateValidator = updateValidator;
        _skillValidator = skillValidator;
    }

    /// <summary>The caller's account details, skills, and the dropdown options.</summary>
    [HttpGet("profile")]
    [ProducesResponseType(typeof(ApiResponse<MyProfileDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var result = await _profileService.GetAsync(User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<MyProfileDto>.SuccessResponse(result));
    }

    /// <summary>The caller's credit balance, for the top-bar chip.</summary>
    [HttpGet("balance")]
    [ProducesResponseType(typeof(ApiResponse<decimal>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBalance(CancellationToken cancellationToken)
    {
        var balance = await _profileService.GetBalanceAsync(User.GetUserId(), cancellationToken);
        return Ok(ApiResponse<decimal>.SuccessResponse(balance));
    }

    /// <summary>Updates name and default area.</summary>
    [HttpPut("profile")]
    [ProducesResponseType(typeof(ApiResponse<MyProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Update([FromBody] UpdateProfileDto request, CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await _profileService.UpdateAsync(User.GetUserId(), request, cancellationToken);
        return Ok(ApiResponse<MyProfileDto>.SuccessResponse(result, "Profile updated."));
    }

    /// <summary>Lists a new skill. Having at least one skill lets the member bid on requests.</summary>
    [HttpPost("skills")]
    [ProducesResponseType(typeof(ApiResponse<MyProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> AddSkill([FromBody] SaveSkillDto request, CancellationToken cancellationToken)
    {
        await _skillValidator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await _profileService.AddSkillAsync(User.GetUserId(), request, cancellationToken);
        return Ok(ApiResponse<MyProfileDto>.SuccessResponse(result, "Skill added."));
    }

    /// <summary>Edits one of the caller's skills.</summary>
    [HttpPut("skills/{skillId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MyProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateSkill(Guid skillId, [FromBody] SaveSkillDto request, CancellationToken cancellationToken)
    {
        await _skillValidator.ValidateAndThrowAsync(request, cancellationToken);
        var result = await _profileService.UpdateSkillAsync(User.GetUserId(), skillId, request, cancellationToken);
        return Ok(ApiResponse<MyProfileDto>.SuccessResponse(result, "Skill updated."));
    }

    /// <summary>Removes one of the caller's skills.</summary>
    [HttpDelete("skills/{skillId:guid}")]
    [ProducesResponseType(typeof(ApiResponse<MyProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveSkill(Guid skillId, CancellationToken cancellationToken)
    {
        var result = await _profileService.RemoveSkillAsync(User.GetUserId(), skillId, cancellationToken);
        return Ok(ApiResponse<MyProfileDto>.SuccessResponse(result, "Skill removed."));
    }
}
