import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import styles from "./AuthLayout.module.css";

interface AuthLayoutProps {
  /** e.g. "Step 1 of 2" — omit for screens with no multi-step flow (Login, Landing). */
  eyebrow?: string;
  heroHeadline: ReactNode;
  heroBody: string;
  /** Number of steps and which one is active, for the progress bar under the hero copy (w-register/w-otp pattern). */
  step?: { current: number; total: number };
  children: ReactNode;
}

/**
 * The dark indigo hero + white form-panel split used across Register and
 * OTP Verify (and, with step omitted, could cover Login/Forgot Password
 * too). Ported 1:1 from the w-register/w-otp wireframes; the hero collapses
 * to a small brand mark on narrow viewports exactly like Login already does
 * — one responsive web app, no separate mobile build.
 */
export function AuthLayout({ eyebrow, heroHeadline, heroBody, step, children }: AuthLayoutProps) {
  return (
    <div className={styles.page}>
      <section className={styles.hero} aria-hidden="true">
        <div className={styles.heroGlow} />
        <Link to="/" className={styles.heroBrand}>
          <span className={styles.brandMark}>H</span>
          <span className={styles.brandName}>HunarLink</span>
        </Link>
        <div className={styles.heroCopy}>
          {eyebrow && <p className={styles.eyebrow}>{eyebrow}</p>}
          <h1>{heroHeadline}</h1>
          <p>{heroBody}</p>
        </div>
        {step && (
          <div className={styles.stepBar}>
            {Array.from({ length: step.total }, (_, i) => (
              <div
                key={i}
                className={i < step.current ? styles.stepFilled : styles.stepEmpty}
              />
            ))}
          </div>
        )}
      </section>

      <section className={styles.formPanel}>
        <div className={styles.formInner}>
          <Link to="/" className={styles.mobileBrand}>
            <span className={styles.brandMarkSmall}>H</span>
          </Link>
          {children}
        </div>
      </section>
    </div>
  );
}
