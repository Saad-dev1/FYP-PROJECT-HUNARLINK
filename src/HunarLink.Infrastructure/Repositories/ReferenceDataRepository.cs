using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class ReferenceDataRepository : IReferenceDataRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ReferenceDataRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Category>> GetActiveCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Location>> GetLocationsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Locations
            .AsNoTracking()
            .OrderBy(l => l.City)
            .ThenBy(l => l.AreaName)
            .ToListAsync(cancellationToken);
    }
}
