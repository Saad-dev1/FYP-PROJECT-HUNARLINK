using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>Read access to a user's activity feed (Dashboard "Recent activity").</summary>
public interface IActivityLogRepository
{
    /// <summary>The user's most recent activity-log entries, newest first, capped at <paramref name="take"/>.</summary>
    Task<IReadOnlyList<ActivityLog>> GetRecentForUserAsync(Guid userId, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages a new activity entry (FR-10). Not persisted on its own — it's
    /// saved as part of the workflow that produced it, so the log and the
    /// action it records commit together.
    /// </summary>
    void Add(ActivityLog log);
}
