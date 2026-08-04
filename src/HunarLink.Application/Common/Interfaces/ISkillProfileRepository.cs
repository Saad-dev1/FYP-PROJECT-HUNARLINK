using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>Read access to a provider's listed skills (FR-2), shown as chips on the Provider Profile screen.</summary>
public interface ISkillProfileRepository
{
    /// <summary>A user's skill entries with Category loaded, oldest first (the order they were added).</summary>
    Task<IReadOnlyList<SkillProfile>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);
}
