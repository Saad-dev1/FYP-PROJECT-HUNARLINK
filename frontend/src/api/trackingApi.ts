import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { CancelResult, JobTracking } from "../types/tracking";

/** Loads a job's timeline and the caller's available next action (FR-6). */
export async function getJobTracking(requestId: string): Promise<JobTracking> {
  const response = await httpClient.get<ApiResponse<JobTracking>>(`/jobs/${requestId}/tracking`);
  return response.data.data as JobTracking;
}

/** Provider: Assigned → In progress. */
export async function startJob(requestId: string): Promise<JobTracking> {
  const response = await httpClient.post<ApiResponse<JobTracking>>(`/jobs/${requestId}/start`);
  return response.data.data as JobTracking;
}

/** Provider: marks the work done, awaiting the requester's confirmation. */
export async function markJobComplete(requestId: string): Promise<JobTracking> {
  const response = await httpClient.post<ApiResponse<JobTracking>>(`/jobs/${requestId}/mark-complete`);
  return response.data.data as JobTracking;
}

/** Requester: confirms completion; the escrowed credits are released to the provider (FR-7). */
export async function confirmJobCompletion(requestId: string): Promise<JobTracking> {
  const response = await httpClient.post<ApiResponse<JobTracking>>(`/jobs/${requestId}/confirm`);
  return response.data.data as JobTracking;
}

/**
 * Cancels a request or job. The requester may cancel while it is Open or Assigned;
 * the assigned provider may back out until they mark it done. Any held credits
 * are returned to the requester.
 */
export async function cancelRequest(requestId: string, reason?: string): Promise<CancelResult> {
  const response = await httpClient.post<ApiResponse<CancelResult>>(`/requests/${requestId}/cancel`, {
    reason: reason?.trim() || null,
  });
  return response.data.data as CancelResult;
}

/** Provider: enters the requester's 4-digit arrival code (physical jobs). */
export async function arriveAtJob(requestId: string, code: string): Promise<JobTracking> {
  const response = await httpClient.post<ApiResponse<JobTracking>>(`/jobs/${requestId}/arrive`, { code });
  return response.data.data as JobTracking;
}

/** Provider: proposes a new amount after inspecting the job (once per job). */
export async function reviseQuote(requestId: string, newAmount: number, reason: string): Promise<JobTracking> {
  const response = await httpClient.post<ApiResponse<JobTracking>>(`/jobs/${requestId}/revise-quote`, { newAmount, reason });
  return response.data.data as JobTracking;
}

/** Requester: accepts or rejects the revised quote. */
export async function respondToRevision(requestId: string, accept: boolean): Promise<JobTracking> {
  const response = await httpClient.post<ApiResponse<JobTracking>>(
    `/jobs/${requestId}/revise-quote/${accept ? "accept" : "reject"}`,
  );
  return response.data.data as JobTracking;
}
