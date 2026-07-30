import type { UserRole } from "./auth";

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.DashboardStatsDto */
export interface DashboardStats {
  creditBalance: number;
  /** Requester: their open requests. Provider: open requests they could still bid on. */
  openCount: number;
  activeJobs: number;
  /** Average received rating (1–5), or null when unrated. */
  rating: number | null;
  ratingCount: number;
}

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.DashboardRequestDto */
export interface DashboardRequest {
  id: string;
  title: string;
  area: string;
  category: string;
  creditBudget: number;
  bidCount: number;
  status: "Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled";
}

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.ActivityItemDto */
export interface ActivityItem {
  action: string;
  details: string | null;
  timestampUtc: string;
}

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.DashboardResponseDto */
export interface DashboardResponse {
  role: UserRole;
  creditBalance: number;
  stats: DashboardStats;
  /** Running balance over recent transactions, oldest→newest. Empty when no history. */
  balanceTrend: number[];
  activeRequests: DashboardRequest[];
  recentActivity: ActivityItem[];
}
