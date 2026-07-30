using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class ActivityLogRepository : IActivityLogRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ActivityLogRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ActivityLog>> GetRecentForUserAsync(Guid userId, int take, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ActivityLogs
            .AsNoTracking()
            .Where(a => a.UserId == userId)
            .OrderByDescending(a => a.TimestampUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public void Add(ActivityLog log)
    {
        _dbContext.ActivityLogs.Add(log);
    }
}
