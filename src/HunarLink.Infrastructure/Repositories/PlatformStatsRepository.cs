using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Enums;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class PlatformStatsRepository : IPlatformStatsRepository
{
    private readonly ApplicationDbContext _dbContext;

    public PlatformStatsRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> CountActiveMembersAsync(CancellationToken cancellationToken = default)
        => _dbContext.Users.AsNoTracking()
            .CountAsync(u => u.IsActive && u.IsEmailVerified && u.Role == UserRole.Member, cancellationToken);

    public Task<int> CountOpenRequestsAsync(CancellationToken cancellationToken = default)
        => _dbContext.ServiceRequests.AsNoTracking()
            .CountAsync(r => r.Status == ServiceRequestStatus.Open, cancellationToken);

    public Task<int> CountBidsPlacedAsync(CancellationToken cancellationToken = default)
        => _dbContext.Bids.AsNoTracking().CountAsync(cancellationToken);
}
