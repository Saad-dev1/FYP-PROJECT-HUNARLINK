/**
 * Compact "time ago" label for activity feeds and request cards, e.g.
 * "just now", "2 min ago", "3 hr ago", "5 days ago". Falls back to a short
 * date once it's more than a week old.
 */
export function timeAgo(isoUtc: string): string {
  const then = new Date(isoUtc).getTime();
  if (Number.isNaN(then)) return "";

  const seconds = Math.max(0, Math.floor((Date.now() - then) / 1000));
  if (seconds < 45) return "just now";

  const minutes = Math.floor(seconds / 60);
  if (minutes < 60) return `${minutes} min ago`;

  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours} hr ago`;

  const days = Math.floor(hours / 24);
  if (days < 7) return `${days} ${days === 1 ? "day" : "days"} ago`;

  return new Date(isoUtc).toLocaleDateString(undefined, { month: "short", day: "numeric" });
}
