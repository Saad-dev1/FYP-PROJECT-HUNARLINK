import { Link } from "react-router-dom";
import { Button } from "../../../components/ui/Button";
import styles from "./LandingPage.module.css";

const STEPS = [
  { title: "Post a request", body: "with a category, area, and credit budget." },
  { title: "Compare bids", body: "and assign the provider you trust." },
  { title: "Credits transfer", body: "automatically once the job's confirmed." },
];

/**
 * Public marketing/landing screen (w-landing). This is the first thing a
 * signed-out visitor sees at "/" — Login and Register are one tap away.
 * The activity numbers are illustrative placeholders (no public stats
 * endpoint exists yet); swap for a real count once one does.
 */
export function LandingPage() {
  return (
    <div className={styles.page}>
      <section className={styles.hero}>
        <div className={styles.heroGlow} aria-hidden="true" />
        <div className={styles.brandRow}>
          <span className={styles.brandMark}>H</span>
          <span className={styles.brandName}>HunarLink</span>
        </div>

        <p className={styles.eyebrow}>Community credit exchange</p>
        <h1 className={styles.headline}>
          Skills traded
          <br />
          on trust, not cash.
        </h1>
        <p className={styles.subhead}>
          Post what you need, get bids from neighbours with real track records, and settle in
          community credits — no money changes hands.
        </p>

        <div className={styles.statsRow}>
          <div className={styles.statItem}>
            <span className={styles.statDot} aria-hidden="true" />
            <span className={styles.statNumber}>1,204</span>
            <p className={styles.statLabel}>active members</p>
          </div>
          <div className={styles.statItem}>
            <span className={styles.statNumber}>312</span>
            <p className={styles.statLabel}>open requests</p>
          </div>
          <div className={styles.statItem}>
            <span className={styles.statNumberGold}>876</span>
            <p className={styles.statLabel}>bids placed</p>
          </div>
        </div>
      </section>

      <section className={styles.ctaPanel}>
        <div className={styles.ctaInner}>
          <h2 className={styles.ctaTitle}>Get started</h2>
          <p className={styles.ctaSubtitle}>
            Join as a requester, a provider, or both — one account covers everything.
          </p>

          <Link to="/register" className={styles.blockLink}>
            <Button fullWidth>Create free account</Button>
          </Link>
          <Link to="/login" className={styles.blockLink}>
            <Button variant="secondary" fullWidth>
              Log in
            </Button>
          </Link>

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

          <p className={styles.footerCaption}>Karachi · Lahore · Islamabad</p>
        </div>
      </section>
    </div>
  );
}
