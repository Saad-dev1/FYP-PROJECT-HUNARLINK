import { httpClient } from "./httpClient";
import type { ApiResponse } from "../types/auth";

/** Mirrors HunarLink.Application.Features.PublicStats.DTOs.PlatformStatsDto */
export interface PlatformStats {
  activeMembers: number;
  openRequests: number;
  bidsPlaced: number;
}

/** Live aggregate platform numbers for the public landing page. No sign-in needed. */
export async function getPlatformStats(): Promise<PlatformStats> {
  const response = await httpClient.get<ApiResponse<PlatformStats>>("/public/stats");
  return response.data.data as PlatformStats;
}
