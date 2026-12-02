import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Button } from "../../../components/ui/Button";
import { Coin } from "../../../components/ui/Coin";
import { Sparkline } from "../../../components/ui/Sparkline";
import {
  IconArrowDownLeft,
  IconArrowUpRight,
  IconDownload,
  IconSend,
  IconSparkles,
  IconUndo,
} from "../../../components/layout/icons";
import { getWalletSummary, getWalletTransactions, transferCredits } from "../../../api/walletApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { WalletSummary, WalletTransaction, WalletTransactionType } from "../../../types/wallet";
import styles from "./WalletPage.module.css";

const PAGE_SIZE = 25;
const EXPORT_PAGE_SIZE = 100;

interface TypeMeta {
  label: string;
  tone: "in" | "out" | "neutral";
  icon: typeof IconSend;
}

const TYPE_META: Record<WalletTransactionType, TypeMeta> = {
  Earn: { label: "Earned", tone: "in", icon: IconArrowDownLeft },
  Spend: { label: "Held / spent", tone: "out", icon: IconArrowUpRight },
  TransferIn: { label: "Received", tone: "in", icon: IconArrowDownLeft },
  TransferOut: { label: "Sent", tone: "out", icon: IconSend },
  Refund: { label: "Refund", tone: "in", icon: IconUndo },
  AdminAdjustment: { label: "Bonus", tone: "in", icon: IconSparkles },
};

function formatAmount(amount: number): string {
  const sign = amount > 0 ? "+" : amount < 0 ? "−" : "";
  return `${sign}${Math.abs(amount).toLocaleString(undefined, { maximumFractionDigits: 2 })}`;
}

function shortDate(iso: string): string {
  return new Date(iso).toLocaleDateString(undefined, { month: "short", day: "numeric" });
}

function csvCell(value: string): string {
  return /[",\n]/.test(value) ? `"${value.replace(/"/g, '""')}"` : value;
}

export function WalletPage() {
  const [summary, setSummary] = useState<WalletSummary | null>(null);
  const [transactions, setTransactions] = useState<WalletTransaction[]>([]);
  const [total, setTotal] = useState(0);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [isLoadingMore, setIsLoadingMore] = useState(false);
  const [isExporting, setIsExporting] = useState(false);

  // transfer form
  const [transferOpen, setTransferOpen] = useState(false);
  const [recipient, setRecipient] = useState("");
  const [amount, setAmount] = useState("");
  const [note, setNote] = useState("");
  const [isSending, setIsSending] = useState(false);
  const [message, setMessage] = useState<{ tone: "success" | "error"; text: string } | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      const [walletSummary, page] = await Promise.all([getWalletSummary(), getWalletTransactions(0, PAGE_SIZE)]);
      setSummary(walletSummary);
      setTransactions(page.items);
      setTotal(page.total);
    } catch (err) {
      setLoadError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleLoadMore() {
    setIsLoadingMore(true);
    try {
      const page = await getWalletTransactions(transactions.length, PAGE_SIZE);
      setTransactions((current) => [...current, ...page.items]);
      setTotal(page.total);
    } catch (err) {
      setMessage({ tone: "error", text: extractErrorMessage(err) });
    } finally {
      setIsLoadingMore(false);
    }
  }

  async function handleTransfer(event: FormEvent) {
    event.preventDefault();
    const value = Number(amount);
    if (!recipient.trim()) {
      setMessage({ tone: "error", text: "Enter the recipient's email or phone number." });
      return;
    }
    if (!Number.isFinite(value) || value <= 0) {
      setMessage({ tone: "error", text: "Enter an amount greater than zero." });
      return;
    }
    setIsSending(true);
    setMessage(null);
    try {
      const result = await transferCredits({ recipient: recipient.trim(), amount: value, note: note.trim() || null });
      setMessage({ tone: "success", text: `Sent ${result.amount} credits to ${result.recipientName}.` });
      setTransferOpen(false);
      setRecipient("");
      setAmount("");
      setNote("");
      await load();
    } catch (err) {
      setMessage({ tone: "error", text: extractErrorMessage(err) });
    } finally {
      setIsSending(false);
    }
  }

  /** Downloads the full history as a CSV file, built in the browser from the paged API. */
  async function handleExport() {
    setIsExporting(true);
    setMessage(null);
    try {
      const rows: WalletTransaction[] = [];
      let all = Infinity;
      while (rows.length < all) {
        const page = await getWalletTransactions(rows.length, EXPORT_PAGE_SIZE);
        all = page.total;
        if (page.items.length === 0) break;
        rows.push(...page.items);
      }

      const lines = [
        ["Date", "Description", "Type", "Amount"].join(","),
        ...rows.map((t) =>
          [new Date(t.timestampUtc).toISOString(), csvCell(t.description), TYPE_META[t.type].label, String(t.amount)].join(","),
        ),
      ];
      const blob = new Blob([lines.join("\n")], { type: "text/csv;charset=utf-8" });
      const url = URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.download = `hunarlink-transactions-${new Date().toISOString().slice(0, 10)}.csv`;
      document.body.appendChild(link);
      link.click();
      link.remove();
      URL.revokeObjectURL(url);
    } catch (err) {
      setMessage({ tone: "error", text: extractErrorMessage(err) });
    } finally {
      setIsExporting(false);
    }
  }

  return (
    <AppShell active="Wallet" title="Credit wallet" subtitle="Your balance, what's held for active jobs, and every credit movement." creditBalance={summary?.balance}>
      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} aria-hidden="true" />}

      {!isLoading && loadError && (
        <div className={styles.errorState} role="alert">
          <p>{loadError}</p>
          <button type="button" className={styles.retryButton} onClick={() => void load()}>
            Try again
          </button>
        </div>
      )}

      {!isLoading && !loadError && summary && (
        <div className={styles.page}>
          {message && (
            <div className={message.tone === "success" ? styles.successBanner : styles.errorBanner} role="status">
              {message.text}
            </div>
          )}

          {/* ================= balance hero ================= */}
          <section className={styles.hero}>
            <div className={styles.heroGlow} aria-hidden="true" />
            <div className={styles.heroMain}>
              <span className={styles.heroLabel}>Available balance</span>
              <Coin value={summary.balance} size="lg" />
              <p className={styles.heroHint}>Credits you can spend or send right now.</p>
            </div>

            <div className={styles.heroStats}>
              <div className={styles.heroStat}>
                <span className={styles.heroLabel}>Held in escrow</span>
                <span className={styles.heroStatValue}>{summary.escrowHeld.toLocaleString()} credits</span>
                <span className={styles.heroStatHint}>For jobs in progress</span>
              </div>
              <div className={styles.heroStat}>
                <span className={styles.heroLabel}>This month</span>
                <span className={`${styles.heroStatValue} ${summary.monthNet >= 0 ? styles.net : styles.netNegative}`}>
                  {formatAmount(summary.monthNet)} net
                </span>
                <span className={styles.heroStatHint}>Change since the 1st</span>
              </div>
            </div>

            <div className={styles.heroActions}>
              <button type="button" className={styles.heroButton} onClick={() => setTransferOpen((open) => !open)}>
                <IconSend width={16} height={16} />
                {transferOpen ? "Close" : "Transfer credits"}
              </button>
            </div>
          </section>

          {/* ================= transfer ================= */}
          {transferOpen && (
            <section className={styles.card}>
              <h3 className={styles.sectionTitle}>Send credits to another member</h3>
              <form onSubmit={handleTransfer} className={styles.transferForm}>
                <label className={styles.field}>
                  <span className={styles.label}>Recipient's email or phone</span>
                  <input
                    className={styles.input}
                    value={recipient}
                    onChange={(e) => setRecipient(e.target.value)}
                    placeholder="hina@example.com or 03xx-xxxxxxx"
                    disabled={isSending}
                    autoFocus
                  />
                </label>
                <div className={styles.fieldRow}>
                  <label className={styles.field}>
                    <span className={styles.label}>Amount (credits)</span>
                    <input
                      className={styles.input}
                      type="number"
                      min="0.01"
                      step="0.01"
                      max={Math.min(summary.balance, summary.maxTransferAmount)}
                      value={amount}
                      onChange={(e) => setAmount(e.target.value)}
                      placeholder="20"
                      disabled={isSending}
                    />
                    <span className={styles.fieldHint}>
                      Up to {Math.min(summary.balance, summary.maxTransferAmount).toLocaleString()} per transfer.
                    </span>
                  </label>
                  <label className={styles.field}>
                    <span className={styles.label}>Note (optional)</span>
                    <input
                      className={styles.input}
                      value={note}
                      onChange={(e) => setNote(e.target.value)}
                      maxLength={100}
                      placeholder="e.g. Thanks for the lift"
                      disabled={isSending}
                    />
                  </label>
                </div>
                <div className={styles.formActions}>
                  <Button type="submit" isLoading={isSending}>
                    Send credits
                  </Button>
                  <button type="button" className={styles.textButton} onClick={() => setTransferOpen(false)} disabled={isSending}>
                    Cancel
                  </button>
                </div>
                <p className={styles.fineprint}>Transfers are instant and can't be undone. Double-check the recipient.</p>
              </form>
            </section>
          )}

          <div className={styles.columns}>
            {/* ================= history ================= */}
            <section className={`${styles.card} ${styles.historyCard}`}>
              <div className={styles.cardHeader}>
                <div>
                  <h3 className={styles.sectionTitle}>Transaction history</h3>
                  <p className={styles.hint}>{total === 0 ? "Nothing yet" : `${total} ${total === 1 ? "transaction" : "transactions"}`}</p>
                </div>
                <button
                  type="button"
                  className={styles.exportButton}
                  onClick={() => void handleExport()}
                  disabled={isExporting || total === 0}
                >
                  <IconDownload width={15} height={15} />
                  {isExporting ? "Preparing…" : "Export CSV"}
                </button>
              </div>

              {transactions.length === 0 ? (
                <p className={styles.empty}>
                  No credit activity yet. Earn credits by completing jobs, or{" "}
                  <Link to="/explore" className={styles.inlineLink}>
                    find a request to bid on
                  </Link>
                  .
                </p>
              ) : (
                <ul className={styles.txList}>
                  {transactions.map((t) => {
                    const meta = TYPE_META[t.type];
                    const Icon = meta.icon;
                    return (
                      <li key={t.id} className={styles.txRow}>
                        <span className={`${styles.txIcon} ${meta.tone === "out" ? styles.iconOut : styles.iconIn}`}>
                          <Icon width={17} height={17} />
                        </span>
                        <div className={styles.txText}>
                          <p className={styles.txTitle}>
                            {t.requestId ? (
                              <Link to={`/requests/${t.requestId}`} className={styles.txLink}>
                                {t.description}
                              </Link>
                            ) : (
                              t.description
                            )}
                          </p>
                          <p className={styles.txMeta}>
                            {meta.label} · {shortDate(t.timestampUtc)}
                          </p>
                        </div>
                        <span className={t.amount >= 0 ? styles.amountIn : styles.amountOut}>{formatAmount(t.amount)}</span>
                      </li>
                    );
                  })}
                </ul>
              )}

              {transactions.length < total && (
                <div className={styles.loadMore}>
                  <Button variant="secondary" type="button" isLoading={isLoadingMore} onClick={() => void handleLoadMore()}>
                    Load more
                  </Button>
                </div>
              )}
            </section>

            {/* ================= trend ================= */}
            <aside className={styles.sideCol}>
              <section className={styles.card}>
                <h3 className={styles.sectionTitle}>30-day trend</h3>
                {summary.trend.length >= 2 ? (
                  <div className={styles.trend}>
                    <Sparkline points={summary.trend} />
                  </div>
                ) : (
                  <p className={styles.empty}>Not enough history to chart yet.</p>
                )}
                <div className={styles.totals}>
                  <div>
                    <span className={styles.totalLabel}>Earned</span>
                    <span className={styles.totalIn}>+{summary.earned30Days.toLocaleString()}</span>
                  </div>
                  <div>
                    <span className={styles.totalLabel}>Spent</span>
                    <span className={styles.totalOut}>−{summary.spent30Days.toLocaleString()}</span>
                  </div>
                </div>
              </section>

              <section className={styles.tipCard}>
                <h3 className={styles.tipTitle}>How credits work</h3>
                <p className={styles.tipText}>
                  When you assign a bid, its credits are held in escrow. They go to the provider when you confirm the job is done, or
                  back to you if it's cancelled.
                </p>
              </section>
            </aside>
          </div>
        </div>
      )}
    </AppShell>
  );
}
