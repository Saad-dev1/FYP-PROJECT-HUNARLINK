using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class RatingRepository : IRatingRepository
{
    private readonly ApplicationDbContext _dbContext;

    public RatingRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<(double? Average, int Count)> GetReceivedSummaryAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var scores = await _dbContext.Ratings
            .AsNoTracking()
            .Where(r => r.RateeId == userId)
            .Select(r => r.Score)
            .ToListAsync(cancellationToken);

        // Averaging in memory keeps the "no ratings yet → null" distinction the
        // UI needs; a SQL AVG would collapse an empty set to 0 and read as a
        // real zero-star score.
        if (scores.Count == 0)
        {
            return (null, 0);
        }

        return (scores.Average(), scores.Count);
    }

    public async Task<IReadOnlyDictionary<Guid, (double Average, int Count)>> GetReceivedSummariesAsync(
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<Guid, (double, int)>();
        }

        // One grouped query for every provider on the screen. Users with no
        // ratings simply don't appear in the result; the caller treats a miss
        // as "unrated" (null average) rather than a real 0.0.
        var grouped = await _dbContext.Ratings
            .AsNoTracking()
            .Where(r => userIds.Contains(r.RateeId))
            .GroupBy(r => r.RateeId)
            .Select(g => new { RateeId = g.Key, Average = g.Average(r => (double)r.Score), Count = g.Count() })
            .ToListAsync(cancellationToken);

        return grouped.ToDictionary(x => x.RateeId, x => (x.Average, x.Count));
    }

    public async Task<Rating?> GetByRaterAsync(Guid serviceRequestId, Guid raterId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ratings
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.ServiceRequestId == serviceRequestId && r.RaterId == raterId, cancellationToken);
    }

    public async Task<IReadOnlySet<Guid>> GetRatedRequestIdsAsync(
        Guid raterId,
        IReadOnlyCollection<Guid> requestIds,
        CancellationToken cancellationToken = default)
    {
        if (requestIds.Count == 0)
        {
            return new HashSet<Guid>();
        }

        var ids = await _dbContext.Ratings
            .AsNoTracking()
            .Where(r => r.RaterId == raterId && requestIds.Contains(r.ServiceRequestId))
            .Select(r => r.ServiceRequestId)
            .ToListAsync(cancellationToken);

        return ids.ToHashSet();
    }

    public async Task AddAsync(Rating rating, CancellationToken cancellationToken = default)
    {
        await _dbContext.Ratings.AddAsync(rating, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Rating>> GetReceivedRatingsAsync(Guid userId, int take, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Ratings
            .AsNoTracking()
            .Include(r => r.Rater)
            .Where(r => r.RateeId == userId)
            .OrderByDescending(r => r.CreatedAtUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
