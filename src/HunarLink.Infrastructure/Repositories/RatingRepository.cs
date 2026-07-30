using HunarLink.Application.Common.Interfaces;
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
}
