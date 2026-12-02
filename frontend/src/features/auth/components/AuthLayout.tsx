import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import styles from "./AuthLayout.module.css";

export interface AuthHighlight {
  icon: ReactNode;
  title: string;
  text: string;
}

interface AuthLayoutProps {
  /** Small pill above the headline, e.g. "Step 1 of 2" or "Community skill exchange". */
  eyebrow?: string;
  heroHeadline: ReactNode;
  heroBody: string;
  /** Optional feature cards under the hero copy. */
  highlights?: AuthHighlight[];
  /** Number of steps and which one is active, for the progress bar under the hero copy (w-register/w-otp pattern). */
  step?: { current: number; total: number };
  children: ReactNode;
}

/**
 * The dark indigo hero + white form-panel split shared by Login, Register,
 * OTP Verify and Forgot Password. The hero is desktop-only; on narrow
 * viewports it collapses to a small brand mark above the form — one
 * responsive web app, no separate mobile build.
 */
export function AuthLayout({ eyebrow, heroHeadline, heroBody, highlights, step, children }: AuthLayoutProps) {
  return (
    <div className={styles.page}>
      <section className={styles.hero} aria-hidden="true">
        <div className={styles.glowA} />
        <div className={styles.glowB} />
        <Link to="/" className={styles.heroBrand} tabIndex={-1}>
          <span className={styles.brandMark}>H</span>
          <span className={styles.brandName}>HunarLink</span>
        </Link>

        <div className={styles.heroCopy}>
          {eyebrow && <p className={styles.eyebrow}>{eyebrow}</p>}
          <h1>{heroHeadline}</h1>
          <p className={styles.heroText}>{heroBody}</p>

          {highlights && (
            <ul className={styles.highlights}>
              {highlights.map((h) => (
                <li key={h.title}>
                  <span className={styles.highlightIcon}>{h.icon}</span>
                  <span>
                    <strong>{h.title}</strong>
                    <small>{h.text}</small>
                  </span>
                </li>
              ))}
            </ul>
          )}

          {step && (
            <div className={styles.stepBar}>
              {Array.from({ length: step.total }, (_, i) => (
                <div key={i} className={i < step.current ? styles.stepFilled : styles.stepEmpty} />
              ))}
            </div>
          )}
        </div>
      </section>

      <section className={styles.formPanel}>
        <div className={styles.formInner}>
          <Link to="/" className={styles.mobileBrand}>
            <span className={styles.brandMarkSmall}>H</span>
            <span className={styles.mobileBrandName}>HunarLink</span>
          </Link>
          {children}
        </div>
      </section>
    </div>
  );
}
