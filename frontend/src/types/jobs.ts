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
  canWithdraw: boolean;
}

/** Mirrors HunarLink.Application.Features.Jobs.DTOs.MyJobsDto */
export interface MyJobs {
  active: JobItem[];
  bidsSent: JobItem[];
  completed: JobItem[];
}
