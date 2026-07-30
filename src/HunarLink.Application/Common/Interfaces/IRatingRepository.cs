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
}
