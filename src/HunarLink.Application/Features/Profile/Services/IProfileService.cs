using HunarLink.Application.Features.Profile.DTOs;

namespace HunarLink.Application.Features.Profile.Services;

/// <summary>
/// The member's own profile and skill profile (FR-2, wireframe w-profile).
/// Every method returns the refreshed profile so the client can re-render in
/// one step.
/// </summary>
public interface IProfileService
{
    Task<MyProfileDto> GetAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The member's current credit balance, for the credit chip shown in the top bar on every screen.</summary>
    Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Updates the editable account details (name, default area).</summary>
    Task<MyProfileDto> UpdateAsync(Guid userId, UpdateProfileDto request, CancellationToken cancellationToken = default);

    /// <summary>Lists a new skill under a predefined category.</summary>
    Task<MyProfileDto> AddSkillAsync(Guid userId, SaveSkillDto request, CancellationToken cancellationToken = default);

    /// <summary>Edits one of the caller's own skills.</summary>
    Task<MyProfileDto> UpdateSkillAsync(Guid userId, Guid skillId, SaveSkillDto request, CancellationToken cancellationToken = default);

    /// <summary>Removes one of the caller's own skills.</summary>
    Task<MyProfileDto> RemoveSkillAsync(Guid userId, Guid skillId, CancellationToken cancellationToken = default);
}
