using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class ChatRepository : IChatRepository
{
    private readonly ApplicationDbContext _dbContext;

    public ChatRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<ChatMessage>> GetForUserAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ChatMessages
            .AsNoTracking()
            .Include(m => m.ServiceRequest)
                .ThenInclude(r => r!.Requester)
            .Include(m => m.Provider)
            .Where(m => m.ProviderId == userId || m.ServiceRequest!.RequesterId == userId)
            .OrderBy(m => m.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ChatMessage>> GetThreadAsync(Guid requestId, Guid providerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ChatMessages
            .Where(m => m.ServiceRequestId == requestId && m.ProviderId == providerId)
            .OrderBy(m => m.CreatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public void Add(ChatMessage message)
    {
        _dbContext.ChatMessages.Add(message);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
