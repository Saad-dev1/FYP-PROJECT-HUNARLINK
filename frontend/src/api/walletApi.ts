import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { TransferInput, TransferResult, WalletSummary, WalletTransactionsPage } from "../types/wallet";

/** Balance, escrow held, monthly net, 30-day totals and trend (FR-7). */
export async function getWalletSummary(): Promise<WalletSummary> {
  const response = await httpClient.get<ApiResponse<WalletSummary>>("/wallet");
  return response.data.data as WalletSummary;
}

/** A page of the credit transaction history, newest first (FR-8). */
export async function getWalletTransactions(skip: number, take: number): Promise<WalletTransactionsPage> {
  const response = await httpClient.get<ApiResponse<WalletTransactionsPage>>("/wallet/transactions", {
    params: { skip, take },
  });
  return response.data.data as WalletTransactionsPage;
}

/** Sends credits to another member by email or phone. */
export async function transferCredits(input: TransferInput): Promise<TransferResult> {
  const response = await httpClient.post<ApiResponse<TransferResult>>("/wallet/transfer", input);
  return response.data.data as TransferResult;
}
