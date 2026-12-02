using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>A member's listed skills (FR-2): shown as chips on the Provider Profile screen and managed on My Profile &amp; Skills.</summary>
public interface ISkillProfileRepository
{
    /// <summary>A user's skill entries with Category loaded, oldest first (the order they were added).</summary>
    Task<IReadOnlyList<SkillProfile>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the user has listed at least one skill. A member with a skill
    /// profile can offer services, i.e. place bids on other people's requests.
    /// </summary>
    Task<bool> HasAnyAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>One skill, tracked, for editing or removing. Null when it doesn't exist.</summary>
    Task<SkillProfile?> GetTrackedByIdAsync(Guid skillId, CancellationToken cancellationToken = default);

    /// <summary>Persists a newly listed skill and saves immediately.</summary>
    Task AddAsync(SkillProfile skill, CancellationToken cancellationToken = default);

    /// <summary>Removes a skill and saves immediately.</summary>
    Task RemoveAsync(SkillProfile skill, CancellationToken cancellationToken = default);

    /// <summary>Commits changes made to a tracked skill.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
