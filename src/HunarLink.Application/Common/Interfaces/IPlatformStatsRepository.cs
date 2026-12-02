namespace HunarLink.Application.Common.Interfaces;

/// <summary>Aggregate, non-personal platform counts for the public landing page.</summary>
public interface IPlatformStatsRepository
{
    /// <summary>Active, verified member accounts (admins excluded).</summary>
    Task<int> CountActiveMembersAsync(CancellationToken cancellationToken = default);

    /// <summary>Requests currently Open for bidding.</summary>
    Task<int> CountOpenRequestsAsync(CancellationToken cancellationToken = default);

    /// <summary>Every bid ever placed (any status).</summary>
    Task<int> CountBidsPlacedAsync(CancellationToken cancellationToken = default);
}
