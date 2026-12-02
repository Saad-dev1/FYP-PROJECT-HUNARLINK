import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Coin } from "../../../components/ui/Coin";
import { CategoryIcon } from "../../../components/ui/CategoryIcon";
import { Sparkline } from "../../../components/ui/Sparkline";
import { StatusPill, type StatusTone } from "../../../components/ui/StatusPill";
import { IconStar } from "../../../components/layout/icons";
import { getDashboard } from "../../../api/dashboardApi";
import { extractErrorMessage } from "../../../api/httpClient";
import { timeAgo } from "../../../utils/formatTime";
import type { DashboardRequest, DashboardResponse } from "../../../types/dashboard";
import styles from "./DashboardPage.module.css";

function requestStatus(request: DashboardRequest): { tone: StatusTone; label: string } {
  switch (request.status) {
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
      return request.bidCount > 0 ? { tone: "info", label: "Bidding" } : { tone: "neutral", label: "Open" };
  }
}

const ACTIVITY_DOTS = ["var(--indigo-600)", "var(--green-600)", "var(--gold-600)"];

export function DashboardPage() {
  const [data, setData] = useState<DashboardResponse | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      setData(await getDashboard());
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  const subtitle = "Overview of your credits, active work, and nearby opportunities.";

  return (
    <AppShell active="Dashboard" title="Dashboard" subtitle={subtitle} creditBalance={data?.creditBalance}>
      {isLoading && <DashboardSkeleton />}

      {!isLoading && error && (
        <div className={styles.errorState} role="alert">
          <p>{error}</p>
          <button type="button" className={styles.retryButton} onClick={() => void load()}>
            Try again
          </button>
        </div>
      )}

      {!isLoading && !error && data && (
        <div className={styles.grid}>
          <div className={styles.mainColumn}>
            <div className={styles.statGrid}>
              <div className={styles.statTile}>
                <span className={styles.eyebrow}>Credit balance</span>
                <Coin value={data.stats.creditBalance} size="lg" />
              </div>
              <div className={styles.statTile}>
                <span className={styles.eyebrow}>Open requests</span>
                <span className={styles.statValue}>{data.stats.openCount}</span>
              </div>
              <div className={styles.statTile}>
                <span className={styles.eyebrow}>Active jobs</span>
                <span className={styles.statValue}>{data.stats.activeJobs}</span>
              </div>
              <div className={styles.statTile}>
                <span className={styles.eyebrow}>Rating</span>
                <span className={`${styles.statValue} ${styles.ratingValue}`}>
                  {data.stats.rating !== null ? (
                    <>
                      {data.stats.rating.toFixed(1)} <IconStar width={16} height={16} />
                    </>
                  ) : (
                    "—"
                  )}
                </span>
              </div>
            </div>

            <section className={styles.card}>
              <div className={styles.cardHeaderRow}>
                <h2 className={styles.cardTitle}>Credit balance trend</h2>
                <span className={styles.mutedTag}>Recent activity</span>
              </div>
              {data.balanceTrend.length >= 2 ? (
                <Sparkline points={data.balanceTrend} />
              ) : (
                <p className={styles.emptyInline}>Not enough history to chart yet.</p>
              )}
            </section>

            {/* ---- My requests: things I asked for ---- */}
            <div className={styles.sectionHeaderRow}>
              <h2 className={styles.sectionTitle}>My active requests</h2>
              <Link to="/requests/new" className={styles.ghostLink}>
                + New request
              </Link>
            </div>

            {data.activeRequests.length > 0 ? (
              <div className={styles.card}>
                {data.activeRequests.map((request, index) => {
                  const status = requestStatus(request);
                  return (
                    <div key={request.id}>
                      {index > 0 && <hr className={styles.divider} />}
                      <Link to={`/requests/${request.id}`} className={styles.requestRow}>
                        <div className={styles.rowLeft}>
                          <CategoryIcon name={request.category} />
                          <div className={styles.requestInfo}>
                            <h3 className={styles.requestTitle}>{request.title}</h3>
                            <p className={styles.requestMeta}>
                              {request.area} · {request.bidCount === 0 ? "no bids yet" : `${request.bidCount} ${request.bidCount === 1 ? "bid" : "bids"}`}
                            </p>
                          </div>
                        </div>
                        <div className={styles.requestRight}>
                          <Coin value={request.creditBudget} />
                          <StatusPill tone={status.tone}>{status.label}</StatusPill>
                        </div>
                      </Link>
                    </div>
                  );
                })}
              </div>
            ) : (
              <div className={styles.emptyCard}>
                <p>You have no active requests right now.</p>
                <Link to="/requests/new" className={styles.ghostLink}>
                  Post a request →
                </Link>
              </div>
            )}

            {/* ---- My work: things I'm doing for others ---- */}
            <div className={styles.sectionHeaderRow} style={{ marginTop: 28 }}>
              <h2 className={styles.sectionTitle}>My work</h2>
              <Link to="/explore" className={styles.ghostLink}>
                Explore requests →
              </Link>
            </div>

            {data.activeWork.length > 0 ? (
              <div className={styles.card}>
                {data.activeWork.map((job, index) => (
                  <div key={job.id}>
                    {index > 0 && <hr className={styles.divider} />}
                    <Link to={`/jobs/${job.id}`} className={styles.requestRow}>
                      <div className={styles.rowLeft}>
                        <CategoryIcon name={job.category} />
                        <div className={styles.requestInfo}>
                          <h3 className={styles.requestTitle}>{job.title}</h3>
                          <p className={styles.requestMeta}>
                            For {job.requester}
                            {job.area ? ` · ${job.area}` : ""}
                          </p>
                        </div>
                      </div>
                      <div className={styles.requestRight}>
                        <Coin value={job.credits} />
                        <StatusPill tone={job.status === "InProgress" ? "success" : "warn"}>
                          {job.status === "InProgress" ? "In progress" : "Assigned"}
                        </StatusPill>
                      </div>
                    </Link>
                  </div>
                ))}
              </div>
            ) : (
              <div className={styles.emptyCard}>
                <p>
                  {data.stats.opportunityCount > 0
                    ? `No jobs assigned to you yet. ${data.stats.opportunityCount} open ${data.stats.opportunityCount === 1 ? "request" : "requests"} you could bid on.`
                    : "No jobs assigned to you yet."}
                </p>
                <Link to="/explore" className={styles.ghostLink}>
                  Browse open requests →
                </Link>
              </div>
            )}
          </div>

          <aside className={styles.sideColumn}>
            <section className={styles.card + " " + styles.cardPad}>
              <h2 className={styles.cardTitle} style={{ marginBottom: 16 }}>
                Recent activity
              </h2>
              {data.recentActivity.length > 0 ? (
                <div className={styles.activityList}>
                  {data.recentActivity.map((item, index) => (
                    <div key={index} className={styles.activityItem}>
                      <span
                        className={styles.activityDot}
                        style={{ background: ACTIVITY_DOTS[index % ACTIVITY_DOTS.length] }}
                      />
                      <div>
                        <p className={styles.activityText}>{item.details ?? item.action}</p>
                        <p className={styles.activityTime}>{timeAgo(item.timestampUtc)}</p>
                      </div>
                    </div>
                  ))}
                </div>
              ) : (
                <p className={styles.emptyInline}>No activity yet — it'll show up here as things happen.</p>
              )}
            </section>

            <section className={styles.promoCard}>
              <h3 className={styles.promoTitle}>Boost your match rate</h3>
              <p className={styles.promoText}>
                Requests with a description over 20 words get 2× more bids on average.
              </p>
              <Link to="/explore" className={styles.promoLink}>
                Explore open requests
              </Link>
            </section>
          </aside>
        </div>
      )}
    </AppShell>
  );
}

function DashboardSkeleton() {
  return (
    <div className={styles.grid} aria-hidden="true">
      <div className={styles.mainColumn}>
        <div className={styles.statGrid}>
          {Array.from({ length: 4 }).map((_, i) => (
            <div key={i} className={`${styles.statTile} ${styles.skeleton}`} style={{ height: 90 }} />
          ))}
        </div>
        <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 180 }} />
        <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 220, marginTop: 20 }} />
      </div>
      <aside className={styles.sideColumn}>
        <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 240 }} />
      </aside>
    </div>
  );
}
