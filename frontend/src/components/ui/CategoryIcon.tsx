import type { ReactElement } from "react";
import {
  IconBolt,
  IconBook,
  IconCar,
  IconDroplet,
  IconHammer,
  IconLaptop,
  IconPen,
  IconPot,
  IconRoller,
  IconScissors,
  IconShirt,
  IconSnowflake,
  IconSparkles,
  IconTag,
  IconTruck,
  IconWrench,
} from "../layout/icons";
import styles from "./CategoryIcon.module.css";

type Tone = "indigo" | "gold" | "green" | "blue" | "red" | "neutral";

interface CategoryStyle {
  icon: (props: { width?: number; height?: number }) => ReactElement;
  tone: Tone;
}

/** One icon + tint per predefined category (SRS 10.2). Unknown / new categories fall back to a neutral tag. */
const CATEGORY_STYLES: Record<string, CategoryStyle> = {
  "it & tech support": { icon: IconLaptop, tone: "indigo" },
  "home repair": { icon: IconWrench, tone: "gold" },
  cleaning: { icon: IconSparkles, tone: "green" },
  delivery: { icon: IconTruck, tone: "blue" },
  design: { icon: IconPen, tone: "red" },
  tutoring: { icon: IconBook, tone: "indigo" },
  plumbing: { icon: IconDroplet, tone: "blue" },
  electrician: { icon: IconBolt, tone: "gold" },
  carpentry: { icon: IconHammer, tone: "red" },
  "ac & appliance repair": { icon: IconSnowflake, tone: "blue" },
  painting: { icon: IconRoller, tone: "green" },
  tailoring: { icon: IconShirt, tone: "indigo" },
  "cooking & catering": { icon: IconPot, tone: "gold" },
  "beauty & salon": { icon: IconScissors, tone: "red" },
  "car & bike repair": { icon: IconCar, tone: "neutral" },
};

const FALLBACK: CategoryStyle = { icon: IconTag, tone: "neutral" };

function styleFor(name: string): CategoryStyle {
  return CATEGORY_STYLES[name.trim().toLowerCase()] ?? FALLBACK;
}

interface CategoryIconProps {
  /** The category name, e.g. "Home Repair". */
  name: string;
  /** "md" for list rows (default), "sm" for inline use such as filter tabs. */
  size?: "md" | "sm";
}

/** A small tinted tile holding the category's icon: the visual anchor on request rows. */
export function CategoryIcon({ name, size = "md" }: CategoryIconProps) {
  const { icon: Icon, tone } = styleFor(name);
  const px = size === "sm" ? 14 : 22;
  return (
    <span className={`${styles.tile} ${styles[tone]} ${size === "sm" ? styles.sm : ""}`} aria-hidden="true">
      <Icon width={px} height={px} />
    </span>
  );
}

/** Just the glyph (no tile), for chips and tabs. */
export function CategoryGlyph({ name, size = 15 }: { name: string; size?: number }) {
  const { icon: Icon } = styleFor(name);
  return <Icon width={size} height={size} />;
}
