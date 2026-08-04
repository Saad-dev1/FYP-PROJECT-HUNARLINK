using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>Read access to a user's received ratings (Dashboard rating stat).</summary>
public interface IRatingRepository
{
    /// <summary>
    /// Average score (1–5) and number of ratings a user has received. Average
    /// is null when they have no ratings yet, so the UI can show "—" rather
    /// than a misleading 0.0.
    /// </summary>
    Task<(double? Average, int Count)> GetReceivedSummaryAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Received-rating summaries for several users at once, keyed by user id —
    /// used to decorate every bid on the Request Detail screen without a query
    /// per provider. Users with no ratings are absent from the map.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, (double Average, int Count)>> GetReceivedSummariesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Individual reviews a user has received, newest first, with the Rater
    /// loaded — powers the Provider Profile "Reviews" list (FR-9, wireframe
    /// w-provider).
    /// </summary>
    Task<IReadOnlyList<Rating>> GetReceivedRatingsAsync(Guid userId, int take, CancellationToken cancellationToken = default);
}
