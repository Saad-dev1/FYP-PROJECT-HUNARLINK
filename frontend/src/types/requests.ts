/** Mirrors HunarLink.Application.Features.Requests.DTOs.CategoryOptionDto */
export interface CategoryOption {
  id: string;
  name: string;
}

/** Mirrors HunarLink.Application.Features.Requests.DTOs.LocationOptionDto */
export interface LocationOption {
  id: string;
  areaName: string;
  city: string | null;
}

/** Mirrors HunarLink.Application.Features.Requests.DTOs.RequestFormOptionsDto */
export interface RequestFormOptions {
  categories: CategoryOption[];
  locations: LocationOption[];
}

/** Body of POST /api/requests — mirrors CreateRequestDto. */
export interface CreateRequestInput {
  categoryId: string;
  locationId: string;
  title: string;
  description: string;
  creditBudget: number;
}

/** Mirrors HunarLink.Application.Features.Requests.DTOs.CreatedRequestDto */
export interface CreatedRequest {
  id: string;
  title: string;
  status: string;
}

/** A request's lifecycle status, matching Domain.Enums.ServiceRequestStatus names. */
export type RequestStatus = "Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled";

/** A bid's status, matching Domain.Enums.BidStatus names. */
export type BidStatus = "Submitted" | "Accepted" | "Rejected" | "Withdrawn";

/** Mirrors HunarLink.Application.Features.Requests.DTOs.BidSummaryDto */
export interface BidSummary {
  id: string;
  providerId: string;
  providerName: string;
  creditAmount: number;
  message: string | null;
  status: BidStatus;
  providerRating: number | null;
  providerRatingCount: number;
  providerCompletedJobs: number;
  isBestValue: boolean;
  createdAtUtc: string;
}

/** Mirrors HunarLink.Application.Features.Requests.DTOs.RequestDetailDto */
export interface RequestDetail {
  id: string;
  title: string;
  description: string;
  category: string;
  area: string;
  creditBudget: number;
  status: RequestStatus;
  assignedBidId: string | null;
  createdAtUtc: string;
  canAssign: boolean;
  bids: BidSummary[];
}
