import styles from "./Coin.module.css";

interface CoinProps {
  /** The credit amount to display next to the coin. */
  value: number | string;
  size?: "sm" | "lg" | "xl";
  /** Use on dark backgrounds (e.g. the wallet hero) so the coin ring stays visible. */
  onDark?: boolean;
  className?: string;
}

/**
 * HunarLink's signature credit coin — a gold disc followed by the amount, in
 * the mono type. Ported 1:1 from the `.coin` element in the high-fidelity
 * wireframes; used anywhere credits appear (Dashboard, Explore, Wallet).
 */
export function Coin({ value, size = "sm", onDark = false, className }: CoinProps) {
  const classNames = [
    styles.coin,
    size === "lg" ? styles.lg : "",
    size === "xl" ? styles.xl : "",
    onDark ? styles.onDark : "",
    className ?? "",
  ]
    .filter(Boolean)
    .join(" ");

  return (
    <span className={classNames}>
      <span className={styles.disc} aria-hidden="true" />
      {value}
    </span>
  );
}
