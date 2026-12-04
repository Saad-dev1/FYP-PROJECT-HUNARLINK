import { useCallback, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Coin } from "../../../components/ui/Coin";
import { StatusPill, type StatusTone } from "../../../components/ui/StatusPill";
import { Button } from "../../../components/ui/Button";
import { IconStar } from "../../../components/layout/icons";
import { getRequestDetail, assignBid } from "../../../api/requestsApi";
import { cancelRequest } from "../../../api/trackingApi";
import { extractErrorMessage } from "../../../api/httpClient";
import { useAuth } from "../../../context/AuthContext";
import { timeAgo } from "../../../utils/formatTime";
import type { BidSummary, RequestDetail, RequestStatus } from "../../../types/requests";
import styles from "./RequestBidsPage.module.css";

function statusPill(status: RequestStatus, hasBids: boolean): { tone: StatusTone; label: string } {
  switch (status) {
    case "InProgress":
      return { tone: "success", label: "In progress" };
    case "Assigned":
      return { tone: "warn", label: "Assigned" };
    case "Completed":
      return { tone: "info", label: "Completed" };
    case "Cancelled":
      return { tone: "danger", label: "Cancelled" };
    case "Open":
    default:
      return hasBids ? { tone: "info", label: "Bidding" } : { tone: "neutral", label: "Open" };
  }
}

function bidStatusPill(status: BidSummary["status"]): { tone: StatusTone; label: string } | null {
  switch (status) {
    case "Accepted":
      return { tone: "success", label: "Assigned" };
    case "Rejected":
      return { tone: "neutral", label: "Not selected" };
    case "Withdrawn":
      return { tone: "neutral", label: "Withdrawn" };
    case "Submitted":
    default:
      return null;
  }
}

function initials(name: string): string {
  return name
    .split(" ")
    .map((part) => part[0])
    .filter(Boolean)
    .slice(0, 2)
    .join("")
    .toUpperCase();
}

function reputationLine(bid: BidSummary): string {
  const parts: string[] = [];
  if (bid.providerRating !== null) {
    parts.push(`${bid.providerRating.toFixed(1)} (${bid.providerRatingCount})`);
  } else {
    parts.push("New provider");
  }
  parts.push(`${bid.providerCompletedJobs} ${bid.providerCompletedJobs === 1 ? "job" : "jobs"}`);
  return parts.join(" · ");
}

export function RequestBidsPage() {
  const { id = "" } = useParams();
  const { user } = useAuth();

  const [detail, setDetail] = useState<RequestDetail | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [confirmingBidId, setConfirmingBidId] = useState<string | null>(null);
  const [assigningBidId, setAssigningBidId] = useState<string | null>(null);
  const [assignError, setAssignError] = useState<string | null>(null);
  const [successMessage, setSuccessMessage] = useState<string | null>(null);

  const [confirmingCancel, setConfirmingCancel] = useState(false);
  const [isCancelling, setIsCancelling] = useState(false);

  const load = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      setDetail(await getRequestDetail(id));
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleAssign(bidId: string) {
    setAssigningBidId(bidId);
    setAssignError(null);
    try {
      const updated = await assignBid(id, bidId);
      setDetail(updated);
      setConfirmingBidId(null);
      const winner = updated.bids.find((b) => b.id === bidId);
      setSuccessMessage(
        winner
          ? `${winner.providerName} is now assigned. ${winner.creditAmount} credits were held for this job.`
          : "Bid assigned."
      );
    } catch (err) {
      setAssignError(extractErrorMessage(err));
    } finally {
      setAssigningBidId(null);
    }
  }

  const hasBids = (detail?.bids.length ?? 0) > 0;
  const myBid = detail?.bids.find((b) => b.providerId === user?.id) ?? null;
  const request = statusPill(detail?.status ?? "Open", hasBids);

  async function handleCancelRequest() {
    setIsCancelling(true);
    setAssignError(null);
    try {
      await cancelRequest(id);
      setConfirmingCancel(false);
      setSuccessMessage("Request cancelled. Bidders have been told.");
      await load();
    } catch (err) {
      setAssignError(extractErrorMessage(err));
    } finally {
      setIsCancelling(false);
    }
  }

  return (
    <AppShell
      active="My jobs"
      title={detail?.title ?? "Request detail"}
      subtitle={
        detail && !detail.isOwner
          ? `Posted by ${detail.requesterName || "another member"}. You're viewing it as a provider who bid.`
          : "Your request: compare bids and assign one provider. Other bids close automatically."
      }
    >
      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 280 }} aria-hidden="true" />}

      {!isLoading && error && (
        <div className={styles.errorState} role="alert">
          <p>{error}</p>
          <div className={styles.errorActions}>
            <button type="button" className={styles.retryButton} onClick={() => void load()}>
              Try again
            </button>
            <Link to="/dashboard" className={styles.backLink}>
              Back to dashboard
            </Link>
          </div>
        </div>
      )}

      {!isLoading && !error && detail && (
        <div className={styles.grid}>
          {/* ---------- bids ---------- */}
          <div className={styles.bidColumn}>
            {successMessage && (
              <div className={styles.successBanner} role="status">
                {successMessage}
              </div>
            )}
            {assignError && (
              <div className={styles.assignError} role="alert">
                {assignError}
              </div>
            )}

            {!detail.isOwner && myBid && (
              <div className={styles.viewerNote} role="note">
                <strong>This is {detail.requesterName || "another member"}'s request.</strong> You bid {myBid.creditAmount}{" "}
                credits, shown below as "Your bid". It's one bid per request, so there's no Place bid button here.{" "}
                {detail.status === "Open"
                  ? `${detail.requesterName.split(" ")[0] || "The requester"} decides which bid to assign.`
                  : ""}
              </div>
            )}

            {!hasBids && (
              <div className={styles.emptyCard}>
                <p className={styles.emptyTitle}>No bids yet.</p>
                <p className={styles.emptyText}>
                  This request is open — providers who match it can place a bid. Check back soon.
                </p>
              </div>
            )}

            {detail.bids.map((bid) => {
              const pill = bidStatusPill(bid.status);
              const isConfirming = confirmingBidId === bid.id;
              const isAssigning = assigningBidId === bid.id;
              return (
                <article
                  key={bid.id}
                  className={`${styles.bidCard} ${bid.isBestValue ? styles.bestValue : ""}`}
                >
                  {bid.isBestValue && (
                    <span className={styles.bestBadge}>
                      <IconStar width={12} height={12} /> Best value
                    </span>
                  )}
                  <div className={styles.bidTop}>
                    <div className={styles.providerBlock}>
                      <span className={styles.avatar}>{initials(bid.providerName)}</span>
                      <div>
                        <h3 className={styles.providerName}>
                          {bid.providerName}
                          {bid.providerId === user?.id && <span className={styles.youTag}>Your bid</span>}
                        </h3>
                        <p className={styles.reputation}>
                          <IconStar width={13} height={13} className={styles.star} />
                          {reputationLine(bid)}
                        </p>
                      </div>
                    </div>
                    <div className={styles.bidAmount}>
                      <Coin value={bid.creditAmount} size="lg" />
                      {pill && <StatusPill tone={pill.tone}>{pill.label}</StatusPill>}
                    </div>
                  </div>

                  {bid.message && <p className={styles.bidMessage}>“{bid.message}”</p>}
                  {bid.visitCharge > 0 && (
                    <p className={styles.bidMessage}>
                      Includes a {bid.visitCharge}-credit visit charge, kept by the provider only if they arrive and
                      the job doesn't go ahead.
                    </p>
                  )}

                  <div className={styles.bidActions}>
                    <Link to={`/providers/${bid.providerId}`} className={styles.viewProfileLink}>
                      View profile
                    </Link>
                    {(detail.isOwner || bid.providerId === user?.id) && (
                      <Link
                        to={`/messages/${detail.id}/${bid.providerId}`}
                        className={styles.viewProfileLink}
                      >
                        {detail.isOwner ? `Message ${bid.providerName.split(" ")[0]}` : "Message requester"}
                      </Link>
                    )}
                  </div>

                  {detail.canAssign && bid.status === "Submitted" && (
                    <div className={styles.bidActions}>
                      {isConfirming ? (
                        <>
                          <span className={styles.confirmText}>
                            Assign {bid.creditAmount} credits to {bid.providerName}? This holds the credits and
                            closes the other bids.
                          </span>
                          <div className={styles.confirmButtons}>
                            <Button type="button" isLoading={isAssigning} onClick={() => void handleAssign(bid.id)}>
                              Confirm assign
                            </Button>
                            <Button
                              type="button"
                              variant="secondary"
                              disabled={isAssigning}
                              onClick={() => setConfirmingBidId(null)}
                            >
                              Cancel
                            </Button>
                          </div>
                        </>
                      ) : (
                        <Button
                          type="button"
                          onClick={() => {
                            setAssignError(null);
                            setConfirmingBidId(bid.id);
                          }}
                        >
                          Assign this bid
                        </Button>
                      )}
                    </div>
                  )}
                </article>
              );
            })}
          </div>

          {/* ---------- request details aside ---------- */}
          <aside className={styles.detailCard}>
            <h2 className={styles.detailTitle}>Request details</h2>
            <div className={styles.detailList}>
              <div className={styles.detailRow}>
                <span className={styles.detailLabel}>Status</span>
                <StatusPill tone={request.tone}>{request.label}</StatusPill>
              </div>
              <div className={styles.detailRow}>
                <span className={styles.detailLabel}>Budget</span>
                <Coin value={detail.creditBudget} />
              </div>
              <div className={styles.detailRow}>
                <span className={styles.detailLabel}>Category</span>
                <span className={styles.detailValue}>{detail.category}</span>
              </div>
              <div className={styles.detailRow}>
                <span className={styles.detailLabel}>Area</span>
                <span className={styles.detailValue}>{detail.area}</span>
              </div>
              <div className={styles.detailRow}>
                <span className={styles.detailLabel}>Service type</span>
                <span className={styles.detailValue}>{detail.serviceMode === "Digital" ? "Digital (remote)" : "Physical (on site)"}</span>
              </div>
              <div className={styles.detailRow}>
                <span className={styles.detailLabel}>Posted</span>
                <span className={styles.detailValue}>{timeAgo(detail.createdAtUtc)}</span>
              </div>
            </div>

            {detail.description && (
              <>
                <hr className={styles.divider} />
                <p className={styles.description}>{detail.description}</p>
              </>
            )}

            {/* Track job (FR-6): only the requester and the provider whose bid was accepted can open it. */}
            {detail.status !== "Open" &&
              detail.status !== "Cancelled" &&
              (detail.isOwner || detail.bids.some((b) => b.status === "Accepted" && b.providerId === user?.id)) && (
                <>
                  <hr className={styles.divider} />
                  <Link to={`/jobs/${detail.id}`} className={styles.viewProfileLink}>
                    Track job →
                  </Link>
                </>
              )}

            {detail.canCancel && (
              <>
                <hr className={styles.divider} />
                {confirmingCancel ? (
                  <div>
                    <p className={styles.confirmText}>Cancel this request? Bidders will be told. Nothing has been charged yet.</p>
                    <div className={styles.confirmButtons}>
                      <Button isLoading={isCancelling} onClick={() => void handleCancelRequest()}>
                        Yes, cancel request
                      </Button>
                      <Button variant="secondary" onClick={() => setConfirmingCancel(false)} disabled={isCancelling}>
                        Keep it
                      </Button>
                    </div>
                  </div>
                ) : (
                  <button type="button" className={styles.viewProfileLink} onClick={() => setConfirmingCancel(true)}>
                    Cancel request
                  </button>
                )}
              </>
            )}

            <hr className={styles.divider} />
            <p className={styles.note}>
              {detail.status === "Open"
                ? "Assigning a bid closes the request to further bids and moves it to Assigned."
                : "This request has been assigned — its bids are now closed."}
            </p>
          </aside>
        </div>
      )}
    </AppShell>
  );
}
