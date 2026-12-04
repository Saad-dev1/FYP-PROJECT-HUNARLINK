import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Button } from "../../../components/ui/Button";
import { Coin } from "../../../components/ui/Coin";
import { getBidContext, placeBid } from "../../../api/requestsApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { BidContext } from "../../../types/requests";
import styles from "./PlaceBidPage.module.css";

/** The reason a provider can't bid, phrased for the blocked-state card. */
function blockedReason(context: BidContext): string {
  if (context.isOwner) return "This is your own request — you can review its bids instead of placing one.";
  if (context.alreadyBid) return "You've already placed a bid on this request. You can track it from the request page.";
  if (!context.hasSkillProfile) return "Add at least one skill to your profile before you bid. Listing what you offer is what lets you provide services.";
  return "This request is no longer open for bids.";
}

export function PlaceBidPage() {
  const { id = "" } = useParams();
  const navigate = useNavigate();

  const [context, setContext] = useState<BidContext | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [amount, setAmount] = useState("");
  const [message, setMessage] = useState("");
  const [visitCharge, setVisitCharge] = useState("");
  const [amountError, setAmountError] = useState<string | null>(null);
  const [formError, setFormError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const load = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      setContext(await getBidContext(id));
    } catch (err) {
      setLoadError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    void load();
  }, [load]);

  async function handleSubmit(event: FormEvent) {
    event.preventDefault();
    setFormError(null);

    const value = Number(amount);
    if (!amount.trim() || Number.isNaN(value) || value <= 0) {
      setAmountError("Enter a bid greater than zero credits.");
      return;
    }
    const visit = context?.serviceMode === "Physical" && visitCharge.trim() ? Number(visitCharge) : 0;
    if (Number.isNaN(visit) || visit < 0 || visit > 30) {
      setAmountError("The visit charge must be between 0 and 30 credits.");
      return;
    }
    if (visit > value) {
      setAmountError("The visit charge is part of your bid, so it can't be more than the bid.");
      return;
    }
    setAmountError(null);

    setIsSubmitting(true);
    try {
      await placeBid(id, { creditAmount: value, message: message.trim() || null, visitCharge: visit });
      // Straight to the request's detail page — now that they've bid, they can
      // see the full bid list and follow whether theirs gets assigned.
      navigate(`/requests/${id}`);
    } catch (err) {
      setFormError(extractErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  }

  const currentBidsHint =
    context && context.currentBids.length > 0
      ? `Current bids: ${context.currentBids.join(" · ")} — bids below the budget are more likely to be assigned.`
      : "No competing bids yet — you'd be the first.";

  return (
    <AppShell
      active="Explore"
      title="Place a bid"
      subtitle="One bid per provider, per open request."
    >
      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 320 }} aria-hidden="true" />}

      {!isLoading && loadError && (
        <div className={styles.errorState} role="alert">
          <p>{loadError}</p>
          <div className={styles.errorActions}>
            <button type="button" className={styles.retryButton} onClick={() => void load()}>
              Try again
            </button>
            <Link to="/explore" className={styles.backLink}>
              Back to explore
            </Link>
          </div>
        </div>
      )}

      {!isLoading && !loadError && context && !context.canBid && (
        <div className={styles.blockedCard}>
          <p className={styles.blockedTitle}>You can't bid on this request.</p>
          <p className={styles.blockedText}>{blockedReason(context)}</p>
          <div className={styles.blockedActions}>
            {!context.hasSkillProfile && !context.isOwner && (
              <Link to="/profile" className={styles.linkButton}>
                Add your skills
              </Link>
            )}
            <Link to={`/requests/${id}`} className={styles.linkButton}>
              View request
            </Link>
            <Link to="/explore" className={styles.backLink}>
              Back to explore
            </Link>
          </div>
        </div>
      )}

      {!isLoading && !loadError && context && context.canBid && (
        <div className={styles.grid}>
          {/* ---------- bid form ---------- */}
          <form className={styles.formCard} onSubmit={handleSubmit} noValidate>
            {formError && (
              <div className={styles.formError} role="alert">
                {formError}
              </div>
            )}

            <div className={styles.summaryCard}>
              <h3 className={styles.summaryTitle}>{context.title}</h3>
              <p className={styles.summaryMeta}>
                {context.area} · {context.category} · requester budget {context.creditBudget} credits
              </p>
            </div>

            <div className={styles.field}>
              <label className={styles.label} htmlFor="bid-amount">
                Your bid (credits)
              </label>
              <input
                id="bid-amount"
                className={styles.amountInput}
                type="number"
                min={1}
                step={1}
                inputMode="numeric"
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
                placeholder="55"
                aria-invalid={Boolean(amountError)}
                autoFocus
              />
              <p className={styles.helpText}>{currentBidsHint}</p>
              {amountError && <p className={styles.errorText}>{amountError}</p>}
            </div>

            {context.serviceMode === "Physical" && (
              <div className={styles.field}>
                <label className={styles.label} htmlFor="bid-visit">
                  Visit charge (credits) <span className={styles.optional}>(part of your bid, max 30)</span>
                </label>
                <input
                  id="bid-visit"
                  className={styles.amountInput}
                  type="number"
                  min={0}
                  max={30}
                  step={1}
                  inputMode="numeric"
                  value={visitCharge}
                  onChange={(e) => setVisitCharge(e.target.value)}
                  placeholder="10"
                />
                <p className={styles.helpText}>
                  You keep this if you arrive and the job doesn't go ahead (for example the requester rejects a
                  revised quote after you inspect it). It covers your travel.
                </p>
              </div>
            )}

            <div className={styles.field}>
              <label className={styles.label} htmlFor="bid-chat">
                Questions before bidding?
              </label>
              <Link to={`/messages/${id}/me`} className={styles.linkButton} id="bid-chat">
                Message the requester (ask for photos or details)
              </Link>
            </div>

            <div className={styles.field}>
              <label className={styles.label} htmlFor="bid-message">
                Message to requester <span className={styles.optional}>(optional)</span>
              </label>
              <textarea
                id="bid-message"
                className={styles.textarea}
                rows={4}
                value={message}
                maxLength={500}
                onChange={(e) => setMessage(e.target.value)}
                placeholder="I can start this weekend — 5 years of experience with jobs like this."
              />
            </div>

            <Button type="submit" isLoading={isSubmitting}>
              Submit bid
            </Button>
          </form>

          {/* ---------- "your standing" aside ---------- */}
          <aside className={styles.standingCard}>
            <h3 className={styles.standingTitle}>Your standing</h3>
            <div className={styles.standingList}>
              <div className={styles.standingRow}>
                <span className={styles.standingLabel}>Rating</span>
                <span className={styles.rating}>
                  {context.standing.rating !== null ? `${context.standing.rating.toFixed(1)} ★` : "Unrated"}
                </span>
              </div>
              <div className={styles.standingRow}>
                <span className={styles.standingLabel}>Jobs completed</span>
                <span className={styles.standingValue}>{context.standing.completedJobs}</span>
              </div>
              <div className={styles.standingRow}>
                <span className={styles.standingLabel}>Balance</span>
                <Coin value={context.standing.balance} />
              </div>
            </div>
            <hr className={styles.divider} />
            <p className={styles.note}>
              No credits move now. The requester's balance is only held if they assign your bid.
            </p>
          </aside>
        </div>
      )}
    </AppShell>
  );
}
