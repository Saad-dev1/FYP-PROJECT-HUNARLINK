import { useCallback, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Coin } from "../../../components/ui/Coin";
import { Button } from "../../../components/ui/Button";
import { StatusPill, type StatusTone } from "../../../components/ui/StatusPill";
import {
  arriveAtJob,
  cancelRequest,
  confirmJobCompletion,
  getJobTracking,
  markJobComplete,
  respondToRevision,
  reviseQuote,
  startJob,
} from "../../../api/trackingApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { JobTracking } from "../../../types/tracking";
import styles from "./JobTrackingPage.module.css";

type StepState = "done" | "current" | "upcoming";

interface Step {
  label: string;
  detail: string;
  state: StepState;
}

function formatStamp(iso: string | null): string | null {
  if (!iso) return null;
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return null;
  return date.toLocaleString(undefined, { month: "short", day: "numeric", hour: "numeric", minute: "2-digit" });
}

function buildSteps(job: JobTracking): Step[] {
  const cancelled = job.status === "Cancelled";
  // A cancelled job keeps whatever progress it had made before it stopped.
  const started = cancelled ? job.startedAtUtc !== null : job.status !== "Assigned";
  const completed = job.status === "Completed";

  return [
    {
      label: "Assigned",
      detail: formatStamp(job.assignedAtUtc) ?? "Bid accepted",
      state: started || cancelled ? "done" : "current",
    },
    {
      label: "In progress",
      detail: started ? (formatStamp(job.startedAtUtc) ? `Started ${formatStamp(job.startedAtUtc)}` : "Work started") : "Not started",
      state: completed || (cancelled && started) ? "done" : started && !cancelled ? "current" : "upcoming",
    },
    {
      label: "Completed",
      detail: cancelled
        ? "Cancelled"
        : completed
        ? (formatStamp(job.completedAtUtc) ?? "Confirmed")
        : job.awaitingConfirmation
          ? "Awaiting confirmation"
          : "Pending",
      state: completed ? "done" : "upcoming",
    },
  ];
}

function statusPill(job: JobTracking): { tone: StatusTone; label: string } {
  if (job.status === "Cancelled") return { tone: "danger", label: "Cancelled" };
  if (job.status === "Completed") return { tone: "info", label: "Completed" };
  if (job.awaitingConfirmation) return { tone: "warn", label: "Awaiting confirmation" };
  if (job.status === "InProgress") return { tone: "success", label: "In progress" };
  return { tone: "warn", label: "Assigned" };
}

export function JobTrackingPage() {
  const { id = "" } = useParams();

  const [job, setJob] = useState<JobTracking | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [isActing, setIsActing] = useState(false);
  const [actionError, setActionError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const [cancelOpen, setCancelOpen] = useState(false);
  const [cancelReason, setCancelReason] = useState("");

  const [arrivalInput, setArrivalInput] = useState("");
  const [reviseOpen, setReviseOpen] = useState(false);
  const [newAmount, setNewAmount] = useState("");
  const [reviseReason, setReviseReason] = useState("");

  const load = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      setJob(await getJobTracking(id));
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    void load();
  }, [load]);

  async function runAction(action: (requestId: string) => Promise<JobTracking>, success: string) {
    setIsActing(true);
    setActionError(null);
    setSuccessMessage(null);
    try {
      setJob(await action(id));
      setSuccessMessage(success);
      return true;
    } catch (err) {
      setActionError(extractErrorMessage(err));
      return false;
    } finally {
      setIsActing(false);
    }
  }

  async function handleConfirm() {
    if (!job) return;
    setIsActing(true);
    setActionError(null);
    setSuccessMessage(null);
    try {
      const updated = await confirmJobCompletion(id);
      setJob(updated);
      setSuccessMessage(
        `Completion confirmed. ${updated.credits} credits released to ${updated.counterparty}.` +
          (updated.firstJobBonusAwarded ? ` It was their first job, so they also earned a ${updated.firstJobBonusAwarded}-credit bonus.` : ""),
      );
    } catch (err) {
      setActionError(extractErrorMessage(err));
    } finally {
      setIsActing(false);
    }
  }

  async function handleCancel() {
    setIsActing(true);
    setActionError(null);
    setSuccessMessage(null);
    try {
      const result = await cancelRequest(id, cancelReason);
      setCancelOpen(false);
      setCancelReason("");
      setJob(await getJobTracking(id));
      setSuccessMessage(
        result.refundedCredits > 0
          ? `Cancelled. ${result.refundedCredits} credits were returned to the requester.`
          : "Cancelled.",
      );
    } catch (err) {
      setActionError(extractErrorMessage(err));
    } finally {
      setIsActing(false);
    }
  }

  // Visit charge the provider kept on a cancelled job (they had checked in on site).
  const visitKept = job && job.status === "Cancelled" && job.arrivedAtUtc ? Math.min(job.visitCharge, job.credits) : 0;

  return (
    <AppShell active="My jobs" title="Job tracking" subtitle="Assigned → In progress → Completed, in sequence only.">
      <Link to="/jobs" className={styles.backLink}>
        ← Back to My jobs
      </Link>

      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} aria-hidden="true" />}

      {!isLoading && error && (
        <div className={styles.errorState} role="alert">
          <p>{error}</p>
          <button type="button" className={styles.retryButton} onClick={() => void load()}>
            Try again
          </button>
        </div>
      )}

      {!isLoading && !error && job && (
        <div className={styles.card}>
          <div className={styles.header}>
            <div>
              <h2 className={styles.title}>{job.title}</h2>
              <p className={styles.meta}>
                {job.viewerRole === "Requester" ? "Provider" : "Requester"}: {job.counterparty}
                {job.area ? ` · ${job.area}` : ""}
              </p>
            </div>
            <div className={styles.headerRight}>
              <Coin value={job.credits} />
              <StatusPill tone={statusPill(job).tone}>{statusPill(job).label}</StatusPill>
            </div>
          </div>

          <ol className={styles.steps} aria-label="Job progress">
            {buildSteps(job).map((step, index) => (
              <li
                key={step.label}
                className={`${styles.step} ${
                  step.state === "done" ? styles.stepDone : step.state === "current" ? styles.stepCurrent : ""
                }`}
                aria-current={step.state === "current" ? "step" : undefined}
              >
                <span className={styles.stepDot}>{step.state === "done" ? "✓" : index + 1}</span>
                <span className={styles.stepLabel}>{step.label}</span>
                <span className={styles.stepDetail}>{step.detail}</span>
              </li>
            ))}
          </ol>

          {job.status === "Cancelled" && (
            <div className={styles.cancelledBanner} role="status">
              <strong>
                Cancelled{job.cancelledBy ? (job.cancelledBy === job.viewerRole ? " by you" : ` by the ${job.cancelledBy.toLowerCase()}`) : ""}.
              </strong>
              <p>
                {visitKept > 0
                  ? `${job.credits - visitKept} credits were returned to ${job.viewerRole === "Requester" ? "your wallet" : "the requester"} and ${visitKept} paid to the provider as the visit charge.`
                  : `${job.credits} credits were returned to ${job.viewerRole === "Requester" ? "your wallet" : "the requester"}.`}
                {job.cancellationReason ? ` Reason: ${job.cancellationReason}` : ""}
              </p>
            </div>
          )}

          {/* ---------- on-site visit: arrival code + visit charge ---------- */}
          {job.requiresArrival && job.status !== "Cancelled" && job.status !== "Completed" && (
            <div className={styles.visitPanel}>
              <div className={styles.visitHead}>
                <strong>On-site visit</strong>
                <span className={styles.visitMeta}>
                  {job.visitCharge > 0 ? `Visit charge: ${job.visitCharge} credits (part of the ${job.credits})` : "No visit charge"}
                </span>
              </div>
              {job.arrivedAtUtc ? (
                <p className={styles.visitText}>✓ Provider checked in {formatStamp(job.arrivedAtUtc)}.</p>
              ) : job.viewerRole === "Requester" ? (
                <>
                  <p className={styles.visitText}>Give this code to {job.counterparty} when they arrive:</p>
                  <p className={styles.arrivalCode}>{job.arrivalCode}</p>
                </>
              ) : (
                <p className={styles.visitText}>When you reach the location, ask {job.counterparty} for the 4-digit arrival code.</p>
              )}
              {job.canArrive && (
                <div className={styles.inlineForm}>
                  <input
                    className={styles.codeInput}
                    value={arrivalInput}
                    onChange={(e) => setArrivalInput(e.target.value.replace(/\D/g, "").slice(0, 4))}
                    placeholder="0000"
                    inputMode="numeric"
                    aria-label="Arrival code"
                  />
                  <Button
                    isLoading={isActing}
                    disabled={arrivalInput.length !== 4}
                    onClick={() =>
                      void runAction((rid) => arriveAtJob(rid, arrivalInput), "Arrival confirmed. Inspect the job, then start it or send a revised quote.")
                    }
                  >
                    Confirm arrival
                  </Button>
                </div>
              )}
            </div>
          )}

          {/* ---------- revised quote ---------- */}
          {job.revision && (
            <div className={styles.visitPanel}>
              <div className={styles.visitHead}>
                <strong>Revised quote</strong>
                <StatusPill tone={job.revision.status === "Pending" ? "warn" : job.revision.status === "Accepted" ? "success" : "danger"}>
                  {job.revision.status}
                </StatusPill>
              </div>
              <p className={styles.visitText}>
                {job.revision.originalCredits} → <strong>{job.revision.revisedCredits} credits</strong>. Reason: {job.revision.reason}
              </p>
              {job.canRespondToRevision && (
                <>
                  <p className={styles.visitText}>
                    {job.revision.revisedCredits > job.revision.originalCredits
                      ? `Accepting holds ${job.revision.revisedCredits - job.revision.originalCredits} more credits from your wallet.`
                      : `Accepting returns ${job.revision.originalCredits - job.revision.revisedCredits} credits to your wallet.`}{" "}
                    Rejecting closes the job
                    {job.arrivedAtUtc && job.visitCharge > 0 ? ` and pays the ${job.visitCharge}-credit visit charge.` : "."}
                  </p>
                  <div className={styles.inlineForm}>
                    <Button
                      isLoading={isActing}
                      onClick={() => void runAction((rid) => respondToRevision(rid, true), "Revised quote accepted.")}
                    >
                      Accept new price
                    </Button>
                    <button
                      type="button"
                      className={styles.dangerButton}
                      disabled={isActing}
                      onClick={() => void runAction((rid) => respondToRevision(rid, false), "Revised quote rejected. The job is closed.")}
                    >
                      Reject and close job
                    </button>
                  </div>
                </>
              )}
              {job.revision.status === "Pending" && job.viewerRole === "Provider" && (
                <p className={styles.visitText}>Waiting for {job.counterparty} to accept or reject.</p>
              )}
            </div>
          )}

          {job.canReviseQuote && !reviseOpen && (
            <button type="button" className={styles.cancelLink} onClick={() => setReviseOpen(true)} disabled={isActing}>
              Job is bigger or smaller than described? Send a revised quote
            </button>
          )}
          {job.canReviseQuote && reviseOpen && (
            <div className={`${styles.cancelPanel} ${styles.revisePanel}`}>
              <p className={styles.cancelText}>
                Propose a new price after inspecting the job (one revision per job). Currently {job.credits} credits.
              </p>
              <label className={styles.cancelLabel}>
                New amount (credits)
                <input
                  className={styles.cancelInput}
                  type="number"
                  min={1}
                  value={newAmount}
                  onChange={(e) => setNewAmount(e.target.value)}
                  disabled={isActing}
                />
              </label>
              <label className={styles.cancelLabel}>
                What did you find?
                <textarea
                  className={styles.cancelInput}
                  value={reviseReason}
                  onChange={(e) => setReviseReason(e.target.value)}
                  maxLength={300}
                  rows={2}
                  placeholder="The pipe under the sink is cracked and needs replacing, not just a washer."
                  disabled={isActing}
                />
              </label>
              <div className={styles.cancelButtons}>
                <Button
                  isLoading={isActing}
                  onClick={() =>
                    void runAction(
                      (rid) => reviseQuote(rid, Number(newAmount), reviseReason),
                      "Revised quote sent. Waiting for the requester.",
                    ).then((ok) => {
                      if (ok) setReviseOpen(false);
                    })
                  }
                >
                  Send revised quote
                </Button>
                <button type="button" className={styles.cancelLink} onClick={() => setReviseOpen(false)} disabled={isActing}>
                  Never mind
                </button>
              </div>
            </div>
          )}

          {successMessage && (
            <div className={styles.successBanner} role="status">
              {successMessage}
            </div>
          )}
          {actionError && (
            <div className={styles.actionError} role="alert">
              {actionError}
            </div>
          )}

          <div className={styles.actions}>
            {job.canStart && (
              <Button
                isLoading={isActing}
                onClick={() => void runAction(startJob, "Job started. Mark it complete when the work is done.")}
              >
                Start job
              </Button>
            )}
            {job.canMarkComplete && (
              <Button
                isLoading={isActing}
                onClick={() => void runAction(markJobComplete, "Marked complete. Waiting for the requester to confirm.")}
              >
                Mark as complete
              </Button>
            )}
            {job.canConfirm && (
              <Button
                isLoading={isActing}
                onClick={() => void handleConfirm()}
              >
                Confirm completion
              </Button>
            )}
            {job.canCancel && !cancelOpen && (
              <button type="button" className={styles.cancelLink} onClick={() => setCancelOpen(true)} disabled={isActing}>
                {job.viewerRole === "Requester" ? "Cancel job" : "Back out of this job"}
              </button>
            )}
            {job.status === "Completed" && (
              <Link to={`/jobs/${job.requestId}/rate`} className={styles.rateLink}>
                Rate {job.counterparty}
              </Link>
            )}
            {job.status === "Completed" && <span className={styles.doneNote}>This job is complete and the credits have been released.</span>}
            <Link
              to={job.viewerRole === "Requester" ? `/messages/${job.requestId}/${job.providerId}` : `/messages/${job.requestId}/me`}
              className={styles.rateLink}
            >
              Message {job.counterparty.split(" ")[0]}
            </Link>
            {job.status === "Assigned" && job.viewerRole === "Requester" && (
              <span className={styles.waitNote}>Waiting for {job.counterparty} to start the job.</span>
            )}
            {job.status === "InProgress" && !job.awaitingConfirmation && job.viewerRole === "Requester" && (
              <span className={styles.waitNote}>{job.counterparty} is working on it. You'll confirm once they mark it complete.</span>
            )}
            {job.awaitingConfirmation && job.viewerRole === "Provider" && (
              <span className={styles.waitNote}>Waiting for {job.counterparty} to confirm completion.</span>
            )}
          </div>

          {job.canCancel && cancelOpen && (
            <div className={styles.cancelPanel}>
              <p className={styles.cancelText}>
                {job.viewerRole === "Requester"
                  ? `Cancel this job? The ${job.credits} credits held for it go back to your wallet and ${job.counterparty} is told.`
                  : `Back out of this job? The ${job.credits} credits go back to ${job.counterparty}, who is told.`}
              </p>
              <label className={styles.cancelLabel}>
                Reason (optional)
                <textarea
                  className={styles.cancelInput}
                  value={cancelReason}
                  onChange={(e) => setCancelReason(e.target.value)}
                  maxLength={300}
                  rows={2}
                  disabled={isActing}
                />
              </label>
              <div className={styles.cancelButtons}>
                <button type="button" className={styles.dangerButton} onClick={() => void handleCancel()} disabled={isActing}>
                  {isActing ? "Cancelling…" : "Yes, cancel it"}
                </button>
                <button type="button" className={styles.cancelLink} onClick={() => setCancelOpen(false)} disabled={isActing}>
                  Keep job
                </button>
              </div>
            </div>
          )}

          <div className={styles.banner}>
            <strong>Status only moves forward</strong>
            <p>
              Out-of-sequence transitions are rejected by the workflow module, and confirming completion releases the {job.credits}{" "}
              held credits to the provider in the same transaction.
            </p>
          </div>
        </div>
      )}
    </AppShell>
  );
}
