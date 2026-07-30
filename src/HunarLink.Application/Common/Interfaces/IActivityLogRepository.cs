using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>Read access to a user's activity feed (Dashboard "Recent activity").</summary>
public interface IActivityLogRepository
{
    /// <summary>The user's most recent activity-log entries, newest first, capped at <paramref name="take"/>.</summary>
    Task<IReadOnlyList<ActivityLog>> GetRecentForUserAsync(Guid userId, int take, CancellationToken cancellationToken = default);
}
