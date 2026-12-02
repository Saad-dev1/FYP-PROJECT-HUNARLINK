/** Mirrors HunarLink.Application.Features.Ratings.DTOs.RatingContextDto */
export interface RatingContext {
  requestId: string;
  title: string;
  /** The other party, who the member is rating. */
  counterparty: string;
  counterpartyRole: "Requester" | "Provider";
  canRate: boolean;
  alreadyRated: boolean;
  existingScore: number | null;
  existingComment: string | null;
}

/** Mirrors HunarLink.Application.Features.Ratings.DTOs.SubmitRatingDto */
export interface SubmitRatingInput {
  score: number;
  comment: string | null;
}
