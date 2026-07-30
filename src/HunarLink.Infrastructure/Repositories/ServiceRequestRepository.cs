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
}
