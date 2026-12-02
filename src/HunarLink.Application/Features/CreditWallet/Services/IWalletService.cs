using HunarLink.Application.Features.CreditWallet.DTOs;

namespace HunarLink.Application.Features.CreditWallet.Services;

/// <summary>
/// The member's credit wallet (FR-7, FR-8): balance, held escrow, history and
/// member-to-member transfers. All credit movements are validated and applied
/// server-side, atomically.
/// </summary>
public interface IWalletService
{
    Task<WalletSummaryDto> GetSummaryAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<WalletTransactionsPageDto> GetTransactionsAsync(Guid userId, int skip, int take, CancellationToken cancellationToken = default);

    /// <summary>
    /// Sends credits to another member. Debits the sender and credits the
    /// recipient in one save, writing a TransferOut and a TransferIn entry.
    /// </summary>
    Task<TransferResultDto> TransferAsync(Guid senderId, TransferRequestDto request, CancellationToken cancellationToken = default);
}
