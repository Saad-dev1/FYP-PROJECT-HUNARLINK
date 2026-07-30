import type { ButtonHTMLAttributes } from "react";
import styles from "./Chip.module.css";

interface ChipProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  /** "skill" = indigo (active/selected), "muted" = neutral grey. */
  tone?: "skill" | "muted";
  /** Render as a static pill instead of a button when there's no onClick. */
  as?: "button" | "span";
  selected?: boolean;
}

/**
 * Small pill used for tags, categories and filter toggles across the app
 * (`.chip` in the wireframes). Renders as a button by default so it can be an
 * interactive filter; pass `as="span"` for a purely decorative tag.
 */
export function Chip({ tone = "skill", as = "button", selected = false, className, children, ...rest }: ChipProps) {
  const classNames = [
    styles.chip,
    tone === "muted" ? styles.muted : styles.skill,
    selected ? styles.selected : "",
    className ?? "",
  ]
    .filter(Boolean)
    .join(" ");

  if (as === "span") {
    return <span className={classNames}>{children}</span>;
  }

  return (
    <button type="button" className={classNames} {...rest}>
      {children}
    </button>
  );
}
