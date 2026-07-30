import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type {
  BidContext,
  CreateRequestInput,
  CreatedRequest,
  PlaceBidInput,
  PlacedBid,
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

/** Loads the context a provider needs to place a bid (FR-4): request summary, competing bids, own standing. */
export async function getBidContext(requestId: string): Promise<BidContext> {
  const response = await httpClient.get<ApiResponse<BidContext>>(`/requests/${requestId}/bid-context`);
  return response.data.data as BidContext;
}

/** Places a provider's bid on an open request (FR-4). One bid per provider, per request. */
export async function placeBid(requestId: string, input: PlaceBidInput): Promise<PlacedBid> {
  const response = await httpClient.post<ApiResponse<PlacedBid>>(`/requests/${requestId}/bids`, input);
  return response.data.data as PlacedBid;
}
