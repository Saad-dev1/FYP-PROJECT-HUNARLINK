import { useCallback, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Chip } from "../../../components/ui/Chip";
import { IconStar } from "../../../components/layout/icons";
import { getProviderProfile } from "../../../api/providerProfileApi";
import { extractErrorMessage } from "../../../api/httpClient";
import type { ProviderProfile, ProviderReview } from "../../../types/providerProfile";
import styles from "./ProviderProfilePage.module.css";

function initials(name: string): string {
  return name
    .split(" ")
    .map((part) => part[0])
    .filter(Boolean)
    .slice(0, 2)
    .join("")
    .toUpperCase();
}

function memberSinceLabel(memberSinceYear: number): string {
  const years = new Date().getFullYear() - memberSinceYear;
  if (years <= 0) return "New";
  return `${years}y`;
}

function reviewDateLabel(isoUtc: string): string {
  return new Date(isoUtc).toLocaleDateString(undefined, { month: "short", year: "numeric" });
}

function Stars({ score }: { score: number }) {
  return (
    <span className={styles.stars} aria-label={`${score} out of 5 stars`}>
      {Array.from({ length: 5 }).map((_, i) => (
        <IconStar key={i} width={13} height={13} className={i < score ? styles.starFilled : styles.starEmpty} />
      ))}
    </span>
  );
}

export function ProviderProfilePage() {
  const { id = "" } = useParams();

  const [profile, setProfile] = useState<ProviderProfile | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      setProfile(await getProviderProfile(id));
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [id]);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <AppShell active="Explore" title={profile?.fullName ?? "Provider profile"} subtitle="Reputation and history before you assign a job.">
      {isLoading && <div className={`${styles.card} ${styles.skeleton}`} style={{ height: 320 }} aria-hidden="true" />}

      {!isLoading && error && (
        <div className={styles.errorState} role="alert">
          <p>{error}</p>
          <div className={styles.errorActions}>
            <button type="button" className={styles.retryButton} onClick={() => void load()}>
              Try again
            </button>
            <Link to="/explore" className={styles.backLink}>
              Back to Explore
            </Link>
          </div>
        </div>
      )}

      {!isLoading && !error && profile && (
        <div className={styles.grid}>
          <div className={styles.mainColumn}>
            <div className={styles.card}>
              <div className={styles.header}>
                <span className={styles.avatar}>{initials(profile.fullName)}</span>
                <div className={styles.headerInfo}>
                  <h2 className={styles.name}>{profile.fullName}</h2>
                  <p className={styles.subline}>
                    {profile.rating !== null ? (
                      <>
                        <Stars score={Math.round(profile.rating)} /> {profile.rating.toFixed(1)}
                      </>
                    ) : (
                      "New provider"
                    )}
                    {profile.area && <> · {profile.area}</>}
                    <> · member since {profile.memberSinceYear}</>
                  </p>
                </div>
              </div>

              <div className={styles.statRow}>
                <div className={styles.statTile}>
                  <span className={styles.eyebrow}>Jobs</span>
                  <span className={styles.statValue}>{profile.completedJobs}</span>
                </div>
                <div className={styles.statTile}>
                  <span className={styles.eyebrow}>Rating</span>
                  <span className={styles.statValue}>
                    {profile.rating !== null ? `${profile.rating.toFixed(1)} (${profile.ratingCount})` : "—"}
                  </span>
                </div>
                <div className={styles.statTile}>
                  <span className={styles.eyebrow}>Member</span>
                  <span className={styles.statValue}>{memberSinceLabel(profile.memberSinceYear)}</span>
                </div>
              </div>
            </div>

            <div className={styles.card}>
              <h3 className={styles.sectionTitle}>Reviews</h3>
              {profile.reviews.length === 0 ? (
                <p className={styles.emptyInline}>No reviews yet.</p>
              ) : (
                <div className={styles.reviewList}>
                  {profile.reviews.map((review: ProviderReview, index: number) => (
                    <div key={review.id}>
                      {index > 0 && <hr className={styles.divider} />}
                      <div className={styles.reviewRow}>
                        <span className={styles.reviewAvatar}>{initials(review.raterName)}</span>
                        <div className={styles.reviewMain}>
                          <Stars score={review.score} />
                          {review.comment && <p className={styles.reviewComment}>&ldquo;{review.comment}&rdquo;</p>}
                          <p className={styles.reviewMeta}>
                            {review.raterName} · {reviewDateLabel(review.createdAtUtc)}
                          </p>
                        </div>
                      </div>
                    </div>
                  ))}
                </div>
              )}
            </div>
          </div>

          <aside className={styles.card}>
            <h3 className={styles.sectionTitle}>Skills</h3>
            {profile.skills.length === 0 ? (
              <p className={styles.emptyInline}>No skills listed yet.</p>
            ) : (
              <div className={styles.skillList}>
                {profile.skills.map((skill) => (
                  <Chip key={skill.id} as="span" tone="skill">
                    {skill.description}
                  </Chip>
                ))}
              </div>
            )}
          </aside>
        </div>
      )}
    </AppShell>
  );
}
