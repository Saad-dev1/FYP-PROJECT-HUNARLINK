/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.DashboardStatsDto */
export interface DashboardStats {
  creditBalance: number;
  /** Requests this member posted that are still open. */
  openCount: number;
  /** Open requests this member could still bid on. */
  opportunityCount: number;
  /** Jobs Assigned / In progress on either side (posted by the member or assigned to them). */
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

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.DashboardWorkDto: a job assigned to this member as provider. */
export interface DashboardWork {
  id: string;
  title: string;
  area: string;
  category: string;
  requester: string;
  credits: number;
  status: "Assigned" | "InProgress";
}

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.ActivityItemDto */
export interface ActivityItem {
  action: string;
  details: string | null;
  timestampUtc: string;
}

/** Mirrors HunarLink.Application.Features.Dashboard.DTOs.DashboardResponseDto */
export interface DashboardResponse {
  creditBalance: number;
  stats: DashboardStats;
  /** Running balance over recent transactions, oldest→newest. Empty when no history. */
  balanceTrend: number[];
  /** Requests this member posted that are still active. */
  activeRequests: DashboardRequest[];
  /** Jobs assigned to this member as provider that are still active. */
  activeWork: DashboardWork[];
  recentActivity: ActivityItem[];
}
