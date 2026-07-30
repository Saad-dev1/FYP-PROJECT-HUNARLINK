using HunarLink.Domain.Common;

namespace HunarLink.Domain.Entities;

/// <summary>
/// Holds one user's community credit balance (FR-7). Every user has exactly
/// one wallet. Balance must only ever change via an atomic CreditTransaction
/// (NFR-3) — never mutated directly.
/// </summary>
public class Wallet : BaseEntity
{
    public Guid UserId { get; set; }
    public User? User { get; set; }

    public decimal Balance { get; set; }

    public ICollection<CreditTransaction> Transactions { get; set; } = new List<CreditTransaction>();
}
