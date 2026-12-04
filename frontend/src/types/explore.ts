/** Mirrors HunarLink.Application.Features.Explore.DTOs.ExploreRequestDto */
export interface ExploreRequest {
  id: string;
  title: string;
  description: string;
  categoryId: string;
  category: string;
  locationId: string;
  area: string;
  creditBudget: number;
  serviceMode: "Physical" | "Digital";
  bidCount: number;
  /** Who posted the request. */
  requesterName: string;
  /** Your own bid on this request, if you already placed one. */
  myBidAmount?: number | null;
  createdAtUtc: string;
}

/** Mirrors HunarLink.Application.Features.Explore.DTOs.CategoryOptionDto */
export interface CategoryOption {
  id: string;
  name: string;
}

/** Mirrors HunarLink.Application.Features.Explore.DTOs.LocationOptionDto */
export interface LocationOption {
  id: string;
  areaName: string;
  city: string | null;
}

/** Mirrors HunarLink.Application.Features.Explore.DTOs.ExploreFiltersDto */
export interface ExploreFilters {
  categories: CategoryOption[];
  locations: LocationOption[];
}

/** Query parameters the Explore screen sends to GET /api/explore/requests. */
export interface ExploreQuery {
  locationId?: string;
  categoryId?: string;
  maxCredits?: number;
  search?: string;
}
