/** Mirrors HunarLink.Application.Features.CreditWallet.DTOs.WalletSummaryDto */
export interface WalletSummary {
  balance: number;
  /** Credits held for jobs the member requested that aren't completed yet. */
  escrowHeld: number;
  /** Net balance change since the start of this month. */
  monthNet: number;
  earned30Days: number;
  spent30Days: number;
  /** Running balance over the last 30 days, oldest to newest. */
  trend: number[];
  maxTransferAmount: number;
}

export type WalletTransactionType = "Earn" | "Spend" | "TransferIn" | "TransferOut" | "AdminAdjustment" | "Refund";

/** Mirrors HunarLink.Application.Features.CreditWallet.DTOs.WalletTransactionDto */
export interface WalletTransaction {
  id: string;
  type: WalletTransactionType;
  description: string;
  /** Signed: negative when credits left the wallet. */
  amount: number;
  timestampUtc: string;
  requestId: string | null;
}

/** Mirrors HunarLink.Application.Features.CreditWallet.DTOs.WalletTransactionsPageDto */
export interface WalletTransactionsPage {
  items: WalletTransaction[];
  total: number;
}

/** Mirrors HunarLink.Application.Features.CreditWallet.DTOs.TransferRequestDto */
export interface TransferInput {
  recipient: string;
  amount: number;
  note: string | null;
}

/** Mirrors HunarLink.Application.Features.CreditWallet.DTOs.TransferResultDto */
export interface TransferResult {
  recipientName: string;
  amount: number;
  newBalance: number;
}
