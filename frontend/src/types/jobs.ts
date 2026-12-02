/** A job row's status — either a RequestStatus or the pending-bid state "Submitted". */
export type JobStatus = "Open" | "Assigned" | "InProgress" | "Completed" | "Cancelled" | "Submitted";

/** Mirrors HunarLink.Application.Features.Jobs.DTOs.JobItemDto */
export interface JobItem {
  requestId: string;
  bidId: string | null;
  title: string;
  counterparty: string;
  credits: number;
  status: JobStatus;
  /** Which side the member is on for this row: they posted it, or they provide it. */
  role: "Requester" | "Provider";
  canWithdraw: boolean;
  /** Completed jobs: the member hasn't rated yet. */
  canRate: boolean;
  /** Completed jobs: the member has already rated. */
  hasRated: boolean;
}

/** Mirrors HunarLink.Application.Features.Jobs.DTOs.MyJobsDto */
export interface MyJobs {
  active: JobItem[];
  bidsSent: JobItem[];
  completed: JobItem[];
}
