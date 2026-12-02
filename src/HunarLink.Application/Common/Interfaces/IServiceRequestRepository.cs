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

    /// <summary>
    /// Credits currently held in escrow for the requester: the accepted bid
    /// amounts of their Assigned / InProgress jobs. Debited at assignment, not
    /// yet released to the provider.
    /// </summary>
    Task<decimal> SumEscrowHeldAsync(Guid requesterId, CancellationToken cancellationToken = default);

    /// <summary>How many requests the user has posted in total (any status), for their profile stats.</summary>
    Task<int> CountPostedByRequesterAsync(Guid requesterId, CancellationToken cancellationToken = default);

    /// <summary>Persists a newly posted request (FR-3) and saves immediately.</summary>
    Task AddAsync(ServiceRequest request, CancellationToken cancellationToken = default);

    /// <summary>
    /// A single request with its Category, Location and Bids (each with its
    /// Provider) loaded, for the Request Detail &amp; Bids screen. Read-only.
    /// </summary>
    Task<ServiceRequest?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// A single request with its Bids loaded and change-tracking on, so the
    /// assignment workflow can mutate the request and its bids in one unit of
    /// work. Null when the request doesn't exist.
    /// </summary>
    Task<ServiceRequest?> GetForAssignmentAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// How many jobs each of the given providers has completed (their assigned
    /// bid on a Completed request), keyed by provider id. Providers with none
    /// are simply absent from the map. Powers the reputation line on each bid.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> CountCompletedJobsForProvidersAsync(
        IReadOnlyCollection<Guid> providerIds,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the given provider has already placed a bid on the request —
    /// enforces "one bid per provider, per open request" (SRS UC-5) before we
    /// try to insert and hit the unique index.
    /// </summary>
    Task<bool> ProviderHasBidAsync(Guid requestId, Guid providerId, CancellationToken cancellationToken = default);

    /// <summary>Persists a newly placed bid (FR-4) and saves immediately, together with any activity staged alongside it.</summary>
    Task AddBidAsync(Bid bid, CancellationToken cancellationToken = default);

    /// <summary>Commits pending changes tracked on the shared context (used by the assignment workflow).</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// A provider's active, actually-assigned jobs (Assigned / InProgress
    /// requests whose accepted bid is theirs), with Requester and Bids
    /// loaded — the My Jobs "Active" tab, provider side. Deliberately
    /// narrower than <see cref="GetActiveByProviderAsync"/>, which also
    /// includes requests they've merely bid on (those surface in "Bids
    /// sent" instead).
    /// </summary>
    Task<IReadOnlyList<ServiceRequest>> GetActiveAssignedByProviderAsync(Guid providerId, CancellationToken cancellationToken = default);

    /// <summary>A provider's still-open, awaiting-decision bids, with the ServiceRequest and its Requester loaded — the My Jobs "Bids sent" tab.</summary>
    Task<IReadOnlyList<Bid>> GetSubmittedBidsForProviderAsync(Guid providerId, CancellationToken cancellationToken = default);

    /// <summary>Completed requests a provider was assigned to, with Requester loaded — the My Jobs "Completed" tab, provider side.</summary>
    Task<IReadOnlyList<ServiceRequest>> GetCompletedByProviderAsync(Guid providerId, CancellationToken cancellationToken = default);

    /// <summary>Completed requests a requester posted, with Bids (and each Provider) loaded — the My Jobs "Completed" tab, requester side.</summary>
    Task<IReadOnlyList<ServiceRequest>> GetCompletedByRequesterAsync(Guid requesterId, CancellationToken cancellationToken = default);

    /// <summary>
    /// A single request with Requester, Category, Location and Bids (each with
    /// its Provider) loaded and change-tracking on, for the Job Tracking
    /// workflow (start / mark done / confirm) so the status change and credit
    /// release commit in one unit of work. Null when it doesn't exist.
    /// </summary>
    Task<ServiceRequest?> GetForTrackingAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>A single bid, tracked, with its ServiceRequest loaded, for the withdraw workflow. Null when it doesn't exist.</summary>
    Task<Bid?> GetBidForWithdrawAsync(Guid bidId, CancellationToken cancellationToken = default);
}
