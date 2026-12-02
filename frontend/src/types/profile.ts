/** Mirrors HunarLink.Application.Features.Profile.DTOs.MySkillDto */
export interface MySkill {
  id: string;
  categoryId: string;
  category: string;
  description: string;
}

/** Mirrors HunarLink.Application.Features.Profile.DTOs.ProfileOptionDto */
export interface ProfileOption {
  id: string;
  name: string;
}

/** Mirrors HunarLink.Application.Features.ProviderProfile.DTOs.ProviderReviewDto */
export interface ProfileReview {
  id: string;
  raterName: string;
  score: number;
  comment: string | null;
  createdAtUtc: string;
}

/** Mirrors HunarLink.Application.Features.Profile.DTOs.MyProfileDto */
export interface MyProfile {
  id: string;
  fullName: string;
  email: string;
  phone: string | null;
  /** Short "about me". Null when the member hasn't written one. */
  bio: string | null;
  memberSinceUtc: string;
  /** Average rating received (1-5), or null while unrated. */
  rating: number | null;
  ratingCount: number;
  /** Jobs completed as the provider. */
  completedJobs: number;
  /** Requests posted, any status. */
  postedRequests: number;
  reviews: ProfileReview[];
  defaultLocationId: string | null;
  defaultArea: string | null;
  /** True once the member has listed at least one skill: that is what lets them bid. */
  isProvider: boolean;
  skills: MySkill[];
  categories: ProfileOption[];
  locations: ProfileOption[];
}

/** Mirrors HunarLink.Application.Features.Profile.DTOs.UpdateProfileDto */
export interface UpdateProfileInput {
  fullName: string;
  defaultLocationId: string | null;
  bio: string | null;
}

/** Mirrors HunarLink.Application.Features.Profile.DTOs.SaveSkillDto */
export interface SaveSkillInput {
  categoryId: string;
  description: string;
}
