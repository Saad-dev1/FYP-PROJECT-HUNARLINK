using HunarLink.Domain.Entities;

namespace HunarLink.Application.Common.Interfaces;

/// <summary>Read access to a user's wallet balance and recent transactions (Dashboard credit tile + trend).</summary>
public interface IWalletRepository
{
    /// <summary>Current credit balance for a user; 0 if they somehow have no wallet yet.</summary>
    Task<decimal> GetBalanceAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>The user's most recent credit transactions, newest first, capped at <paramref name="take"/>.</summary>
    Task<IReadOnlyList<CreditTransaction>> GetRecentTransactionsAsync(Guid userId, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// The user's wallet with change-tracking on, so a workflow (e.g. assigning
    /// a bid) can debit the balance atomically alongside recording the matching
    /// <see cref="CreditTransaction"/>. Null if the user somehow has no wallet.
    /// </summary>
    Task<Wallet?> GetTrackedByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Stages a new credit movement (NFR-3: every balance change is an atomic,
    /// auditable transaction). Not persisted until the owning workflow saves.
    /// </summary>
    void AddTransaction(CreditTransaction transaction);
}
