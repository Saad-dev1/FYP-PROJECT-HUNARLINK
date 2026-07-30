import styles from "./StatusPill.module.css";

export type StatusTone = "success" | "info" | "warn" | "danger" | "neutral";

interface StatusPillProps {
  tone: StatusTone;
  children: React.ReactNode;
}

/** Coloured status badge with a leading dot (`.status` in the wireframes). */
export function StatusPill({ tone, children }: StatusPillProps) {
  return <span className={`${styles.status} ${styles[tone]}`}>{children}</span>;
}
