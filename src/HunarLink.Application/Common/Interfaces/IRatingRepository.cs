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

    /// <summary>The rating this rater already left on a job, or null. One rating per party per job (UC-10).</summary>
    Task<Rating?> GetByRaterAsync(Guid serviceRequestId, Guid raterId, CancellationToken cancellationToken = default);

    /// <summary>Which of the given requests the rater has already rated, so My Jobs can show "Rate" only where it applies.</summary>
    Task<IReadOnlySet<Guid>> GetRatedRequestIdsAsync(Guid raterId, IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken = default);

    /// <summary>Persists a new rating and saves immediately, together with any activity staged alongside it.</summary>
    Task AddAsync(Rating rating, CancellationToken cancellationToken = default);
}
