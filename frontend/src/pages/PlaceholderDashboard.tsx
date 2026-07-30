import { useAuth } from "../context/AuthContext";
import styles from "./PlaceholderDashboard.module.css";

interface PlaceholderDashboardProps {
  roleLabel: string;
}

/**
 * Deliberately minimal. Only the Login screen was in scope for this pass —
 * this page exists solely so the role-based redirect after login has
 * somewhere real to land. Swap for the actual Dashboard/Explore/Admin
 * screens as they're built next.
 */
export function PlaceholderDashboard({ roleLabel }: PlaceholderDashboardProps) {
  const { user, logout } = useAuth();

  return (
    <div className={styles.wrap}>
      <div className={styles.card}>
        <h1>Welcome, {user?.fullName ?? "there"} 👋</h1>
        <p>
          You're signed in as <strong>{roleLabel}</strong>. This is a placeholder — the real{" "}
          {roleLabel.toLowerCase()} dashboard is next on the build list.
        </p>
        <button onClick={logout}>Log out</button>
      </div>
    </div>
  );
}
