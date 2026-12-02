import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { RatingContext, SubmitRatingInput } from "../types/rating";

/** Who the member would be rating on a job, and whether they still can (FR-9). */
export async function getRatingContext(requestId: string): Promise<RatingContext> {
  const response = await httpClient.get<ApiResponse<RatingContext>>(`/jobs/${requestId}/rating`);
  return response.data.data as RatingContext;
}

/** Submits the member's rating of the other party. Once per party per job. */
export async function submitRating(requestId: string, input: SubmitRatingInput): Promise<RatingContext> {
  const response = await httpClient.post<ApiResponse<RatingContext>>(`/jobs/${requestId}/rating`, input);
  return response.data.data as RatingContext;
}
