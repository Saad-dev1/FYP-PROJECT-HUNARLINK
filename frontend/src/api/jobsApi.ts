import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { MyJobs } from "../types/jobs";

/** Loads the caller's Active / Bids sent / Completed work for the My Jobs screen (FR-4/FR-6). */
export async function getMyJobs(): Promise<MyJobs> {
  const response = await httpClient.get<ApiResponse<MyJobs>>("/jobs");
  return response.data.data as MyJobs;
}

/** Withdraws one of the caller's still-open bids (My Jobs "Bids sent" → Withdraw). */
export async function withdrawBid(bidId: string): Promise<void> {
  await httpClient.post<ApiResponse<object>>(`/jobs/bids/${bidId}/withdraw`);
}
