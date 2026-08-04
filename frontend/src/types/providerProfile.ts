/** Mirrors HunarLink.Application.Features.ProviderProfile.DTOs.ProviderSkillDto */
export interface ProviderSkill {
  id: string;
  description: string;
  category: string;
}

/** Mirrors HunarLink.Application.Features.ProviderProfile.DTOs.ProviderReviewDto */
export interface ProviderReview {
  id: string;
  raterName: string;
  score: number;
  comment: string | null;
  createdAtUtc: string;
}

/** Mirrors HunarLink.Application.Features.ProviderProfile.DTOs.ProviderProfileDto */
export interface ProviderProfile {
  id: string;
  fullName: string;
  area: string | null;
  memberSinceYear: number;
  rating: number | null;
  ratingCount: number;
  completedJobs: number;
  skills: ProviderSkill[];
  reviews: ProviderReview[];
}
