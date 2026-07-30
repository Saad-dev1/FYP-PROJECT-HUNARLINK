import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";
import type { DashboardResponse } from "../types/dashboard";

/** Loads the authenticated user's role-based dashboard (GET /api/dashboard). */
export async function getDashboard(): Promise<DashboardResponse> {
  const response = await httpClient.get<ApiResponse<DashboardResponse>>("/dashboard");
  return response.data.data as DashboardResponse;
}
