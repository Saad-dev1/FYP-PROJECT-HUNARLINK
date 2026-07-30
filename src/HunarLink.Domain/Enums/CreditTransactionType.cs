namespace HunarLink.Domain.Enums;

/// <summary>
/// Every wallet balance change must be recorded as one of these, per
/// NFR-3 (atomic, auditable credit movements).
/// </summary>
public enum CreditTransactionType
{
    Earn = 0,
    Spend = 1,
    TransferIn = 2,
    TransferOut = 3,
    AdminAdjustment = 4
}
