using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace HunarLink.Infrastructure.Repositories;

public class WalletRepository : IWalletRepository
{
    private readonly ApplicationDbContext _dbContext;

    public WalletRepository(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => w.Balance)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CreditTransaction>> GetRecentTransactionsAsync(Guid userId, int take, CancellationToken cancellationToken = default)
    {
        return await _dbContext.CreditTransactions
            .AsNoTracking()
            .Where(t => t.Wallet!.UserId == userId)
            .OrderByDescending(t => t.TimestampUtc)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<Wallet?> GetTrackedByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Wallets
            .FirstOrDefaultAsync(w => w.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<CreditTransaction>> GetTransactionsPageAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default)
    {
        return await _dbContext.CreditTransactions
            .AsNoTracking()
            .Where(t => t.Wallet!.UserId == userId)
            .OrderByDescending(t => t.TimestampUtc)
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> CountTransactionsAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.CreditTransactions
            .AsNoTracking()
            .CountAsync(t => t.Wallet!.UserId == userId, cancellationToken);
    }

    public async Task<IReadOnlyList<CreditTransaction>> GetTransactionsSinceAsync(Guid userId, DateTime sinceUtc, CancellationToken cancellationToken = default)
    {
        return await _dbContext.CreditTransactions
            .AsNoTracking()
            .Where(t => t.Wallet!.UserId == userId && t.TimestampUtc >= sinceUtc)
            .OrderBy(t => t.TimestampUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public void AddTransaction(CreditTransaction transaction)
    {
        _dbContext.CreditTransactions.Add(transaction);
    }
}
