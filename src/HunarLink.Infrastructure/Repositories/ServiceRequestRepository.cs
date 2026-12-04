using System.Linq.Expressions;
using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class ServiceRequestRepository : IServiceRequestRepository
{
    // Expressed as explicit OR comparisons (not a collection .Contains) so EF
    // Core reliably translates it against the string-converted Status column.
    private static readonly Expression<Func<ServiceRequest, bool>> IsActive =
        r => r.Status == ServiceRequestStatus.Open
             || r.Status == ServiceRequestStatus.Assigned
             || r.Status == ServiceRequestStatus.InProgress;

    private readonly ApplicationDbContext _dbContext;

    public ServiceRequestRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ServiceRequest>> GetActiveByRequesterAsync(Guid requesterId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Category)
            .Include(r => r.Location)
            .Include(r => r.Bids)
                .ThenInclude(b => b.Provider)
            .Where(IsActive)
            .Where(r => r.RequesterId == requesterId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceRequest>> GetActiveByProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Category)
            .Include(r => r.Location)
            .Include(r => r.Bids)
            .Where(IsActive)
            .Where(r => r.Bids.Any(b => b.ProviderId == providerId))
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountOpenOpportunitiesForProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(
                r => r.Status == ServiceRequestStatus.Open
                     && r.RequesterId != providerId
                     && !r.Bids.Any(b => b.ProviderId == providerId),
                cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceRequest>> GetOpenRequestsAsync(
        Guid? locationId,
        Guid? categoryId,
        decimal? maxCredits,
        string? search,
        Guid excludeRequesterId,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Category)
            .Include(r => r.Requester)
            .Include(r => r.Location)
            .Include(r => r.Bids)
            .Where(r => r.Status == ServiceRequestStatus.Open && r.RequesterId != excludeRequesterId);

        if (locationId is not null)
        {
            query = query.Where(r => r.LocationId == locationId.Value);
        }

        if (categoryId is not null)
        {
            query = query.Where(r => r.CategoryId == categoryId.Value);
        }

        if (maxCredits is not null)
        {
            query = query.Where(r => r.CreditBudget <= maxCredits.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(r =>
                EF.Functions.Like(r.Title, $"%{term}%") ||
                EF.Functions.Like(r.Description, $"%{term}%"));
        }

        return await query
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(ServiceRequest request, CancellationToken cancellationToken = default)
    {
        await _dbContext.ServiceRequests.AddAsync(request, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<ServiceRequest?> GetDetailAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Requester)
            .Include(r => r.Category)
            .Include(r => r.Location)
            .Include(r => r.Bids)
                .ThenInclude(b => b.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<ServiceRequest?> GetForAssignmentAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Tracked (no AsNoTracking): the assignment workflow mutates this
        // request and its bids, then commits them via SaveChangesAsync.
        return await _dbContext.ServiceRequests
            .Include(r => r.Bids)
                .ThenInclude(b => b.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<decimal> SumEscrowHeldAsync(Guid requesterId, CancellationToken cancellationToken = default)
    {
        // Join each active job to its accepted bid. Summed in memory on purpose:
        // a SUM() over a correlated subquery is rejected by SQL Server at runtime,
        // and a member only ever has a handful of active jobs.
        var amounts = await _dbContext.Bids
            .AsNoTracking()
            .Where(b => b.ServiceRequest!.RequesterId == requesterId
                        && b.Id == b.ServiceRequest.AssignedBidId
                        && (b.ServiceRequest.Status == ServiceRequestStatus.Assigned
                            || b.ServiceRequest.Status == ServiceRequestStatus.InProgress))
            .Select(b => b.CreditAmount)
            .ToListAsync(cancellationToken);

        return amounts.Sum();
    }

    public async Task<int> CountPostedByRequesterAsync(Guid requesterId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .CountAsync(r => r.RequesterId == requesterId, cancellationToken);
    }

    public async Task<ServiceRequest?> GetForTrackingAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Tracked: the tracking workflow mutates the request's status/timestamps
        // and stages wallet + transaction changes on the same context.
        return await _dbContext.ServiceRequests
            .Include(r => r.Requester)
            .Include(r => r.Category)
            .Include(r => r.Location)
            .Include(r => r.Bids)
                .ThenInclude(b => b.Provider)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountCompletedJobsForProvidersAsync(
        IReadOnlyCollection<Guid> providerIds,
        CancellationToken cancellationToken = default)
    {
        if (providerIds.Count == 0)
        {
            return new Dictionary<Guid, int>();
        }

        // A "completed job" for a provider = a Completed request whose assigned
        // bid is theirs. Joining request→assigned bid keeps this to one query.
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Where(r => r.Status == ServiceRequestStatus.Completed && r.AssignedBidId != null)
            .Join(
                _dbContext.Bids.AsNoTracking(),
                r => r.AssignedBidId,
                b => b.Id,
                (r, b) => b.ProviderId)
            .Where(providerId => providerIds.Contains(providerId))
            .GroupBy(providerId => providerId)
            .Select(g => new { ProviderId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.ProviderId, x => x.Count, cancellationToken);
    }

    public async Task<bool> ProviderHasBidAsync(Guid requestId, Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bids
            .AsNoTracking()
            .AnyAsync(b => b.ServiceRequestId == requestId && b.ProviderId == providerId, cancellationToken);
    }

    public async Task AddBidAsync(Bid bid, CancellationToken cancellationToken = default)
    {
        // Any activity staged on the shared context (see PlaceBidAsync) commits
        // with the bid in this single save, so the offer and its log entries
        // land together.
        await _dbContext.Bids.AddAsync(bid, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    private static readonly Expression<Func<ServiceRequest, bool>> IsActiveAssigned =
        r => r.Status == ServiceRequestStatus.Assigned || r.Status == ServiceRequestStatus.InProgress;

    public async Task<IReadOnlyList<ServiceRequest>> GetActiveAssignedByProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Requester)
            .Include(r => r.Category)
            .Include(r => r.Location)
            .Include(r => r.Bids)
            .Where(IsActiveAssigned)
            .Where(r => r.Bids.Any(b => b.Id == r.AssignedBidId && b.ProviderId == providerId))
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Bid>> GetSubmittedBidsForProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Bids
            .AsNoTracking()
            .Include(b => b.ServiceRequest)
                .ThenInclude(r => r!.Requester)
            .Where(b => b.ProviderId == providerId && b.Status == BidStatus.Submitted)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceRequest>> GetCompletedByProviderAsync(Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Requester)
            .Include(r => r.Bids)
            .Where(r => r.Status == ServiceRequestStatus.Completed)
            .Where(r => r.Bids.Any(b => b.Id == r.AssignedBidId && b.ProviderId == providerId))
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ServiceRequest>> GetCompletedByRequesterAsync(Guid requesterId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ServiceRequests
            .AsNoTracking()
            .Include(r => r.Bids)
                .ThenInclude(b => b.Provider)
            .Where(r => r.Status == ServiceRequestStatus.Completed && r.RequesterId == requesterId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Bid?> GetBidForWithdrawAsync(Guid bidId, CancellationToken cancellationToken = default)
    {
        // Tracked (no AsNoTracking): the withdraw workflow mutates this bid's
        // Status, then commits it via SaveChangesAsync.
        return await _dbContext.Bids
            .Include(b => b.ServiceRequest)
            .FirstOrDefaultAsync(b => b.Id == bidId, cancellationToken);
    }
}
