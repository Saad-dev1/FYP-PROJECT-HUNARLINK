import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Coin } from "../../../components/ui/Coin";
import { StatusPill, type StatusTone } from "../../../components/ui/StatusPill";
import { getMyJobs, withdrawBid } from "../../../api/jobsApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { JobItem, JobStatus, MyJobs } from "../../../types/jobs";
import styles from "./MyJobsPage.module.css";

type TabKey = "active" | "bidsSent" | "completed";

function statusPill(status: JobStatus): { tone: StatusTone; label: string } {
  switch (status) {
    case "InProgress":
      return { tone: "success", label: "In progress" };
    case "Assigned":
      return { tone: "warn", label: "Assigned" };
    case "Completed":
      return { tone: "info", label: "Completed" };
    case "Cancelled":
      return { tone: "danger", label: "Cancelled" };
    case "Submitted":
      return { tone: "neutral", label: "Bid sent" };
    case "Open":
    default:
      return { tone: "neutral", label: "Open" };
  }
}

export function MyJobsPage() {
  const [data, setData] = useState<MyJobs | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [tab, setTab] = useState<TabKey>("active");

  const [withdrawingBidId, setWithdrawingBidId] = useState<string | null>(null);
  const [withdrawError, setWithdrawError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      setData(await getMyJobs());
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleWithdraw(bidId: string) {
    setWithdrawingBidId(bidId);
    setWithdrawError(null);
    try {
      await withdrawBid(bidId);
      await load();
    } catch (err) {
      setWithdrawError(extractErrorMessage(err));
    } finally {
      setWithdrawingBidId(null);
    }
  }

  const rows: JobItem[] = data ? (tab === "active" ? data.active : tab === "bidsSent" ? data.bidsSent : data.completed) : [];

  const tabs: { key: TabKey; label: string; count: number }[] = [
    { key: "active", label: "Active", count: data?.active.length ?? 0 },
    { key: "bidsSent", label: "Bids sent", count: data?.bidsSent.length ?? 0 },
    { key: "completed", label: "Completed", count: data?.completed.length ?? 0 },
  ];

  return (
    <AppShell active="My jobs" title="My jobs" subtitle="Requests you posted and work you provide, in one place.">
      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 280 }} aria-hidden="true" />}

      {!isLoading && error && (
        <div className={styles.errorState} role="alert">
          <p>{error}</p>
          <button type="button" className={styles.retryButton} onClick={() => void load()}>
            Try again
          </button>
        </div>
      )}

      {!isLoading && !error && data && (
        <>
          <div className={styles.tabs} role="tablist">
            {tabs.map((t) => (
              <button
                key={t.key}
                type="button"
                role="tab"
                aria-selected={tab === t.key}
                className={tab === t.key ? styles.tabActive : styles.tab}
                onClick={() => setTab(t.key)}
              >
                {t.label} ({t.count})
              </button>
            ))}
          </div>

          {withdrawError && (
            <div className={styles.assignError} role="alert">
              {withdrawError}
            </div>
          )}

          <div className={styles.card}>
            {rows.length === 0 ? (
              <div className={styles.emptyCard}>
                <p className={styles.emptyTitle}>Nothing here yet.</p>
                <p className={styles.emptyText}>
                  {tab === "active" && "Jobs you're actively working on or waiting on will show up here."}
                  {tab === "bidsSent" && "Bids you place on open requests will show up here."}
                  {tab === "completed" && "Finished jobs will show up here."}
                </p>
                <Link to="/explore" className={styles.ghostLink}>
                  Explore open requests →
                </Link>
              </div>
            ) : (
              <div className={styles.tableWrap}>
                <table className={styles.table}>
                  <thead>
                    <tr>
                      <th>Job</th>
                      <th>With</th>
                      <th>Credits</th>
                      <th>Status</th>
                      <th />
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((row) => {
                      const pill = statusPill(row.status);
                      return (
                        <tr key={row.bidId ?? row.requestId}>
                          <td>
                            <Link to={`/requests/${row.requestId}`} className={styles.jobTitle}>
                              {row.title}
                            </Link>
                            <span className={row.role === "Requester" ? styles.roleTagRequest : styles.roleTagProvide}>
                              {row.role === "Requester" ? "You requested" : "You're providing"}
                            </span>
                          </td>
                          <td data-label="With">{row.counterparty}</td>
                          <td data-label="Credits">
                            <Coin value={row.credits} />
                          </td>
                          <td data-label="Status">
                            <StatusPill tone={pill.tone}>{pill.label}</StatusPill>
                          </td>
                          <td className={styles.actionCell}>
                            {tab === "bidsSent" && row.bidId && row.canWithdraw && (
                              <button
                                type="button"
                                className={styles.actionLink}
                                disabled={withdrawingBidId === row.bidId}
                                onClick={() => void handleWithdraw(row.bidId!)}
                              >
                                {withdrawingBidId === row.bidId ? "Withdrawing…" : "Withdraw"}
                              </button>
                            )}
                            {tab === "active" && (row.status === "Assigned" || row.status === "InProgress") && (
                              <Link to={`/jobs/${row.requestId}`} className={styles.actionLink}>
                                Update status
                              </Link>
                            )}
                            {tab === "completed" && row.canRate && (
                              <Link to={`/jobs/${row.requestId}/rate`} className={styles.actionLink}>
                                Rate
                              </Link>
                            )}
                            {tab === "completed" && row.hasRated && <span className={styles.ratedTag}>Rated ✓</span>}
                          </td>
                        </tr>
                      );
                    })}
                  </tbody>
                </table>
              </div>
            )}
          </div>
        </>
      )}
    </AppShell>
  );
}
