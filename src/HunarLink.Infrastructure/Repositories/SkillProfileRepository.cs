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

    public async Task<bool> HasAnyAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SkillProfiles
            .AsNoTracking()
            .AnyAsync(s => s.UserId == userId, cancellationToken);
    }

    public async Task<SkillProfile?> GetTrackedByIdAsync(Guid skillId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.SkillProfiles
            .FirstOrDefaultAsync(s => s.Id == skillId, cancellationToken);
    }

    public async Task AddAsync(SkillProfile skill, CancellationToken cancellationToken = default)
    {
        await _dbContext.SkillProfiles.AddAsync(skill, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(SkillProfile skill, CancellationToken cancellationToken = default)
    {
        _dbContext.SkillProfiles.Remove(skill);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
