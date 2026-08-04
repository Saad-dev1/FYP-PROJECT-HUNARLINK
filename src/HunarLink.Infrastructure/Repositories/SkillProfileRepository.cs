using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class SkillProfileRepository : ISkillProfileRepository
{
    private readonly ApplicationDbContext _dbContext;

    public SkillProfileRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SkillProfile>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SkillProfiles
            .AsNoTracking()
            .Include(s => s.Category)
            .Where(s => s.UserId == userId)
            .OrderBy(s => s.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }
}
