using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>
/// Read access to <see cref="ServiceRequest"/> for the Dashboard and Explore
/// screens. Kept as a focused interface (not a generic repository) so each
/// method maps to a real query one of those screens needs.
/// </summary>
public interface IServiceRequestRepository
{
    /// <summary>
    /// A requester's own still-active requests (Open / Assigned / InProgress),
    /// newest first, with Category, Location and Bids loaded for the Dashboard
    /// "My active requests" list and its stat counts.
    /// </summary>
    Task<IReadOnlyList<ServiceRequest>> GetActiveByRequesterAsync(Guid requesterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Active requests a provider has bid on (Open / Assigned / InProgress),
    /// newest first, with Category, Location and Bids loaded — the provider's
    /// equivalent of the requester's active-work list.
    /// </summary>
    Task<IReadOnlyList<ServiceRequest>> GetActiveByProviderAsync(Guid providerId, CancellationToken cancellationToken = default);

    /// <summary>Count of open requests a provider could still bid on (open, not their own, not already bid on).</summary>
    Task<int> CountOpenOpportunitiesForProviderAsync(Guid providerId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Open requests for the Explore screen, filtered by the predefined area,
    /// category, a maximum credit budget and a free-text search — and never
    /// including the caller's own requests (you can't bid on your own job).
    /// </summary>
    Task<IReadOnlyList<ServiceRequest>> GetOpenRequestsAsync(
        Guid? locationId,
        Guid? categoryId,
        decimal? maxCredits,
        string? search,
        Guid excludeRequesterId,
        CancellationToken cancellationToken = default);
}
