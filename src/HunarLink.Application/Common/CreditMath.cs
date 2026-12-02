using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;

namespace HunarLink.Application.Common;

/// <summary>Small pure helpers for reasoning about credit movements; shared by the Dashboard and the Wallet.</summary>
public static class CreditMath
{
    /// <summary>The effect of a transaction on the owner's balance: negative for credits leaving the wallet, positive otherwise.</summary>
    public static decimal Signed(CreditTransactionType type, decimal amount) => type switch
    {
        CreditTransactionType.Spend or CreditTransactionType.TransferOut => -amount,
        _ => amount
    };

    public static decimal Signed(CreditTransaction transaction) => Signed(transaction.Type, transaction.Amount);

    /// <summary>
    /// Rebuilds the running balance across the given transactions (oldest to
    /// newest) by working backwards from the current balance, so the last point
    /// always equals the balance shown elsewhere. Empty when there's no history.
    /// </summary>
    public static List<decimal> BuildTrend(IEnumerable<CreditTransaction> transactions, decimal currentBalance)
    {
        var ordered = transactions.OrderBy(t => t.TimestampUtc).ToList();
        if (ordered.Count == 0)
        {
            return new List<decimal>();
        }

        var running = currentBalance - ordered.Sum(Signed);
        var points = new List<decimal>(ordered.Count + 1) { running };
        foreach (var transaction in ordered)
        {
            running += Signed(transaction);
            points.Add(running);
        }

        return points;
    }
}
