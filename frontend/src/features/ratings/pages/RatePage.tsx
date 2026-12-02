import { useCallback, useEffect, useState, type FormEvent } from "react";
import { Link, useParams } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Button } from "../../../components/ui/Button";
import { IconStar } from "../../../components/layout/icons";
import { getRatingContext, submitRating } from "../../../api/ratingApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { RatingContext } from "../../../types/rating";
import styles from "./RatePage.module.css";

const COMMENT_MAX = 500;
const LABELS = ["", "Poor", "Fair", "Good", "Very good", "Excellent"];

function initials(name: string): string {
  return name
    .split(" ")
    .map((part) => part[0])
    .filter(Boolean)
    .slice(0, 2)
    .join("")
    .toUpperCase();
}

function Stars({ value, size = 18 }: { value: number; size?: number }) {
  return (
    <span className={styles.staticStars} aria-label={`${value} out of 5 stars`}>
      {Array.from({ length: 5 }).map((_, i) => (
        <IconStar key={i} width={size} height={size} className={i < value ? styles.starOn : styles.starOff} />
      ))}
    </span>
  );
}

export function RatePage() {
  const { id = "" } = useParams();

  const [context, setContext] = useState<RatingContext | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);

  const [score, setScore] = useState(0);
  const [hover, setHover] = useState(0);
  const [comment, setComment] = useState("");
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [justSubmitted, setJustSubmitted] = useState(false);

  const load = useCallback(async () => {
    setIsLoading(true);
    setLoadError(null);
    try {
      setContext(await getRatingContext(id));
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
    if (score === 0) {
      setSubmitError("Choose a star rating first.");
      return;
    }
    setIsSubmitting(true);
    setSubmitError(null);
    try {
      setContext(await submitRating(id, { score, comment: comment.trim() || null }));
      setJustSubmitted(true);
    } catch (err) {
      setSubmitError(extractErrorMessage(err));
    } finally {
      setIsSubmitting(false);
    }
  }

  const shown = hover || score;

  return (
    <AppShell active="My jobs" title="Rate & review" subtitle="Your feedback builds trust across the community.">
      <Link to="/jobs" className={styles.backLink}>
        ← Back to My jobs
      </Link>

      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} aria-hidden="true" />}

      {!isLoading && loadError && (
        <div className={styles.errorState} role="alert">
          <p>{loadError}</p>
          <button type="button" className={styles.retryButton} onClick={() => void load()}>
            Try again
          </button>
        </div>
      )}

      {!isLoading && !loadError && context && (
        <div className={styles.card}>
          <span className={styles.avatar}>{initials(context.counterparty)}</span>

          {/* ---------- already rated / just submitted ---------- */}
          {context.alreadyRated && (
            <>
              <h2 className={styles.title}>{justSubmitted ? "Thanks for your feedback!" : "You've rated this job"}</h2>
              <p className={styles.subtitle}>
                {justSubmitted
                  ? `Your review of ${context.counterparty} has been saved.`
                  : `Your review of ${context.counterparty} for "${context.title}".`}
              </p>
              <Stars value={context.existingScore ?? 0} size={28} />
              {context.existingComment && <p className={styles.savedComment}>&ldquo;{context.existingComment}&rdquo;</p>}
              <div className={styles.doneActions}>
                <Link to="/jobs" className={styles.primaryLink}>
                  Back to My jobs
                </Link>
              </div>
            </>
          )}

          {/* ---------- not rateable yet ---------- */}
          {!context.alreadyRated && !context.canRate && (
            <>
              <h2 className={styles.title}>You can rate this once it's completed</h2>
              <p className={styles.subtitle}>
                Reviews open when the job is confirmed complete. Come back after the work is done.
              </p>
              <div className={styles.doneActions}>
                <Link to={`/jobs/${context.requestId}`} className={styles.primaryLink}>
                  View job
                </Link>
              </div>
            </>
          )}

          {/* ---------- the form ---------- */}
          {context.canRate && (
            <form onSubmit={handleSubmit} className={styles.form}>
              <h2 className={styles.title}>
                {context.counterpartyRole === "Provider"
                  ? `How was ${context.counterparty}'s service?`
                  : `How was working with ${context.counterparty}?`}
              </h2>
              <p className={styles.subtitle}>{context.title}</p>

              <div
                className={styles.starPicker}
                role="radiogroup"
                aria-label="Star rating"
                onMouseLeave={() => setHover(0)}
              >
                {[1, 2, 3, 4, 5].map((value) => (
                  <button
                    key={value}
                    type="button"
                    role="radio"
                    aria-checked={score === value}
                    aria-label={`${value} ${value === 1 ? "star" : "stars"}: ${LABELS[value]}`}
                    className={styles.starButton}
                    onMouseEnter={() => setHover(value)}
                    onFocus={() => setHover(value)}
                    onBlur={() => setHover(0)}
                    onClick={() => {
                      setScore(value);
                      setSubmitError(null);
                    }}
                    disabled={isSubmitting}
                  >
                    <IconStar width={40} height={40} className={value <= shown ? styles.starOn : styles.starOff} />
                  </button>
                ))}
              </div>
              <p className={styles.scoreLabel} aria-live="polite">
                {shown > 0 ? LABELS[shown] : "Tap a star to rate"}
              </p>

              <label className={styles.field}>
                <span className={styles.label}>Add a comment (optional)</span>
                <textarea
                  className={styles.input}
                  value={comment}
                  onChange={(e) => setComment(e.target.value)}
                  maxLength={COMMENT_MAX}
                  rows={4}
                  placeholder="What went well? What could be better?"
                  disabled={isSubmitting}
                />
                <span className={styles.counter}>
                  {comment.length}/{COMMENT_MAX}
                </span>
              </label>

              {submitError && (
                <div className={styles.errorBanner} role="alert">
                  {submitError}
                </div>
              )}

              <Button type="submit" fullWidth isLoading={isSubmitting}>
                Submit rating
              </Button>
            </form>
          )}
        </div>
      )}
    </AppShell>
  );
}
