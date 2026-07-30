import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { ExploreFilters, ExploreQuery, ExploreRequest } from "../types/explore";

/** Loads the categories + areas that populate the Explore filter panel. */
export async function getExploreFilters(): Promise<ExploreFilters> {
  const response = await httpClient.get<ApiResponse<ExploreFilters>>("/explore/filters");
  return response.data.data as ExploreFilters;
}

/** Loads open requests matching the given filters (empty query = everything open). */
export async function getExploreRequests(query: ExploreQuery): Promise<ExploreRequest[]> {
  const response = await httpClient.get<ApiResponse<ExploreRequest[]>>("/explore/requests", {
    // Axios drops undefined params, so only the filters the user actually set are sent.
    params: {
      locationId: query.locationId,
      categoryId: query.categoryId,
      maxCredits: query.maxCredits,
      search: query.search?.trim() || undefined,
    },
  });
  return response.data.data as ExploreRequest[];
}
