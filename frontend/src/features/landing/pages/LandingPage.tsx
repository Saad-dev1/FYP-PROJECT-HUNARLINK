import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { ArrowIcon } from "../../auth/components/authIcons";
import { getPlatformStats, type PlatformStats } from "../../../api/publicApi";
import authFormStyles from "../../auth/components/AuthForm.module.css";
import styles from "./LandingPage.module.css";

const STEPS = [
  { title: "Post a request", body: "with a category, area, and credit budget." },
  { title: "Compare bids", body: "and assign the provider you trust." },
  { title: "Credits transfer", body: "automatically once the job's confirmed." },
];

/**
 * Public marketing/landing screen (w-landing). This is the first thing a
 * signed-out visitor sees at "/" — Login and Register are one tap away.
 * The activity numbers are live counts from the public stats endpoint; the
 * row stays hidden if they can't be loaded rather than showing made-up figures.
 */
export function LandingPage() {
  const [stats, setStats] = useState<PlatformStats | null>(null);

  useEffect(() => {
    let cancelled = false;
    getPlatformStats()
      .then((value) => {
        if (!cancelled) setStats(value);
      })
      .catch(() => {
        // Marketing numbers are optional; the page works without them.
      });
    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <div className={styles.page}>
      <section className={styles.hero}>
        <div className={styles.glowA} aria-hidden="true" />
        <div className={styles.glowB} aria-hidden="true" />
        <div className={styles.brandRow}>
          <span className={styles.brandMark}>H</span>
          <span className={styles.brandName}>HunarLink</span>
        </div>

        <p className={styles.eyebrow}>Community credit exchange</p>
        <h1 className={styles.headline}>
          Skills traded
          <br />
          on trust, <em>not cash.</em>
        </h1>
        <p className={styles.subhead}>
          Post what you need, get bids from neighbours with real track records, and settle in
          community credits — no money changes hands.
        </p>

        {stats && (
          <div className={styles.statsRow}>
            <div className={styles.statItem}>
              <span className={styles.statDot} aria-hidden="true" />
              <span className={styles.statNumber}>{stats.activeMembers.toLocaleString()}</span>
              <p className={styles.statLabel}>{stats.activeMembers === 1 ? "active member" : "active members"}</p>
            </div>
            <div className={styles.statItem}>
              <span className={styles.statNumber}>{stats.openRequests.toLocaleString()}</span>
              <p className={styles.statLabel}>{stats.openRequests === 1 ? "open request" : "open requests"}</p>
            </div>
            <div className={styles.statItem}>
              <span className={styles.statNumberGold}>{stats.bidsPlaced.toLocaleString()}</span>
              <p className={styles.statLabel}>{stats.bidsPlaced === 1 ? "bid placed" : "bids placed"}</p>
            </div>
          </div>
        )}
      </section>

      <section className={styles.ctaPanel}>
        <div className={styles.ctaInner}>
          <h2 className={styles.ctaTitle}>Get started</h2>
          <p className={styles.ctaSubtitle}>
            One account covers everything: request help, offer your skills, or do both.
          </p>

          <Link to="/register" className={styles.primaryLink}>
            Create free account
            <ArrowIcon />
          </Link>
          <Link to="/login" className={authFormStyles.altBtn}>
            Log in
          </Link>

          <p className={styles.stepsHeading}>How it works</p>
          <div className={styles.stepsList}>
            {STEPS.map((step, index) => (
              <div key={step.title} className={styles.stepRow}>
                <div className={styles.stepNumber}>{index + 1}</div>
                <p className={styles.stepText}>
                  <b>{step.title}</b> {step.body}
                </p>
              </div>
            ))}
          </div>

          <ul className={styles.cities} aria-label="Available in">
            <li>Karachi</li>
            <li>Lahore</li>
            <li>Islamabad</li>
          </ul>
        </div>
      </section>
    </div>
  );
}
