/** Mirrors HunarLink.Application.Features.Tracking.DTOs.JobTrackingDto */
export interface JobTracking {
  requestId: string;
  title: string;
  area: string;
  counterparty: string;
  credits: number;
  status: "Assigned" | "InProgress" | "Completed" | "Cancelled";
  awaitingConfirmation: boolean;
  viewerRole: "Requester" | "Provider";
  assignedAtUtc: string | null;
  startedAtUtc: string | null;
  completionRequestedAtUtc: string | null;
  completedAtUtc: string | null;
  canStart: boolean;
  canMarkComplete: boolean;
  canConfirm: boolean;
  /** Requester before work starts; provider until they mark it done. */
  canCancel: boolean;
  cancelledAtUtc: string | null;
  /** Who cancelled, when Cancelled. */
  cancelledBy: "Requester" | "Provider" | null;
  cancellationReason: string | null;
  /** Set on the confirm response when the provider's first job earned the cold-start bonus. */
  firstJobBonusAwarded: number | null;
}

/** Mirrors HunarLink.Application.Features.Cancellation.DTOs.CancelResultDto */
export interface CancelResult {
  requestId: string;
  status: "Cancelled";
  /** Credits returned to the requester's wallet; 0 when nothing was held yet. */
  refundedCredits: number;
}
