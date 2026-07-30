import { useId } from "react";

interface SparklineProps {
  /** Y values in data order (oldest→newest). Fewer than 2 points renders nothing. */
  points: number[];
  height?: number;
  className?: string;
}

const WIDTH = 560;

/**
 * Lightweight area sparkline for the credit-balance trend (wireframe
 * w-dashboard). Pure SVG, no charting dependency — the project deliberately
 * avoids extra libraries.
 */
export function Sparkline({ points, height = 120, className }: SparklineProps) {
  const gradientId = useId();

  if (points.length < 2) {
    return null;
  }

  const min = Math.min(...points);
  const max = Math.max(...points);
  const range = max - min || 1;
  const stepX = WIDTH / (points.length - 1);

  // Leave a little vertical padding so the line never touches the edges.
  const toY = (value: number) => {
    const padded = height - 12;
    return 6 + padded - ((value - min) / range) * padded;
  };

  const coords = points.map((value, index) => `${index * stepX},${toY(value).toFixed(1)}`);
  const line = coords.join(" ");
  const area = `0,${height} ${line} ${WIDTH},${height}`;

  return (
    <svg
      viewBox={`0 0 ${WIDTH} ${height}`}
      width="100%"
      height={height}
      preserveAspectRatio="none"
      className={className}
      role="img"
      aria-label="Credit balance trend"
    >
      <defs>
        <linearGradient id={gradientId} x1="0" y1="0" x2="0" y2="1">
          <stop offset="0%" stopColor="#3A4CD1" stopOpacity="0.22" />
          <stop offset="100%" stopColor="#3A4CD1" stopOpacity="0" />
        </linearGradient>
      </defs>
      <polygon points={area} fill={`url(#${gradientId})`} />
      <polyline points={line} fill="none" stroke="#3A4CD1" strokeWidth="2.5" />
    </svg>
  );
}
