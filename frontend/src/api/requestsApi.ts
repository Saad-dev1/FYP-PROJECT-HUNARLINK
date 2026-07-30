import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type {
  CreateRequestInput,
  CreatedRequest,
  RequestDetail,
  RequestFormOptions,
} from "../types/requests";

/** Loads the category + area options for the Post Request form. */
export async function getRequestFormOptions(): Promise<RequestFormOptions> {
  const response = await httpClient.get<ApiResponse<RequestFormOptions>>("/requests/form-options");
  return response.data.data as RequestFormOptions;
}

/** Posts a new service request (FR-3). Returns the created request's id so the caller can route to it. */
export async function createRequest(input: CreateRequestInput): Promise<CreatedRequest> {
  const response = await httpClient.post<ApiResponse<CreatedRequest>>("/requests", input);
  return response.data.data as CreatedRequest;
}

/** Loads a request with its bids for the Request Detail & Bids screen (FR-4). */
export async function getRequestDetail(id: string): Promise<RequestDetail> {
  const response = await httpClient.get<ApiResponse<RequestDetail>>(`/requests/${id}`);
  return response.data.data as RequestDetail;
}

/** Assigns a bid to a provider, closing the request to further bids (FR-4/FR-7). Returns the updated detail. */
export async function assignBid(requestId: string, bidId: string): Promise<RequestDetail> {
  const response = await httpClient.post<ApiResponse<RequestDetail>>(`/requests/${requestId}/assign`, { bidId });
  return response.data.data as RequestDetail;
}
