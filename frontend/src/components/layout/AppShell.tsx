import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import { useAuth, dashboardPathForRole } from "../../context/AuthContext";
import { Coin } from "../ui/Coin";
import {
  IconBell,
  IconBriefcase,
  IconChat,
  IconChevronDown,
  IconCompass,
  IconGear,
  IconGrid,
  IconLogout,
  IconMenu,
  IconPlus,
  IconSearch,
  IconShield,
  IconWallet,
} from "./icons";
import styles from "./AppShell.module.css";

/** Which sidebar item is highlighted. Matches the labels below. */
export type NavKey = "Dashboard" | "Explore" | "Post request" | "My jobs";

interface AppShellProps {
  active: NavKey;
  title: string;
  subtitle?: string;
  /** Shown in the topbar credit chip; omitted until the screen has loaded a balance. */
  creditBalance?: number;
  children: ReactNode;
}

interface NavItem {
  label: string;
  icon: ReactNode;
  to?: string;
  adminOnly?: boolean;
}

export function AppShell({ active, title, subtitle, creditBalance, children }: AppShellProps) {
  const { user, logout } = useAuth();
  const navigate = useNavigate();

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [menuOpen, setMenuOpen] = useState(false);
  const [search, setSearch] = useState("");
  const menuRef = useRef<HTMLDivElement>(null);

  // Built screens link out; the rest are visibly present but flagged "Soon"
  // so the shell reads as the real app without pretending unfinished sections work.
  const navItems: NavItem[] = [
    { label: "Dashboard", icon: <IconGrid />, to: dashboardPathForRole(user?.role ?? "Requester") },
    { label: "Explore", icon: <IconCompass />, to: "/explore" },
    { label: "Post request", icon: <IconPlus />, to: "/requests/new" },
    { label: "My jobs", icon: <IconBriefcase />, to: "/jobs" },
    { label: "Wallet", icon: <IconWallet /> },
    { label: "Notifications", icon: <IconBell /> },
    { label: "Hunar Bot", icon: <IconChat /> },
    { label: "Admin", icon: <IconShield />, adminOnly: true },
    { label: "Settings", icon: <IconGear /> },
  ];

  useEffect(() => {
    if (!menuOpen) return;
    function onClick(event: MouseEvent) {
      if (menuRef.current && !menuRef.current.contains(event.target as Node)) {
        setMenuOpen(false);
      }
    }
    document.addEventListener("mousedown", onClick);
    return () => document.removeEventListener("mousedown", onClick);
  }, [menuOpen]);

  const initials = (user?.fullName ?? "U")
    .split(" ")
    .map((part) => part[0])
    .slice(0, 2)
    .join("")
    .toUpperCase();

  function handleSearch(event: FormEvent) {
    event.preventDefault();
    const term = search.trim();
    if (!term) return;
    // The topbar search is the real Explore search — hand the term off and let
    // Explore run the query.
    navigate("/explore", { state: { search: term } });
    setDrawerOpen(false);
  }

  const sidebar = (
    <nav className={styles.sidebar} aria-label="Primary">
      <Link to={dashboardPathForRole(user?.role ?? "Requester")} className={styles.logo}>
        <span className={styles.logoMark}>H</span>
        <span className={styles.logoText}>HunarLink</span>
      </Link>

      {navItems
        .filter((item) => !item.adminOnly || user?.role === "Admin")
        .map((item) => {
          const isActive = item.label === active;
          if (item.to) {
            return (
              <Link
                key={item.label}
                to={item.to}
                className={isActive ? styles.navItemActive : styles.navItem}
                aria-current={isActive ? "page" : undefined}
                onClick={() => setDrawerOpen(false)}
              >
                <span className={styles.navIcon}>{item.icon}</span>
                {item.label}
              </Link>
            );
          }
          return (
            <span key={item.label} className={styles.navItemDisabled} aria-disabled="true">
              <span className={styles.navIcon}>{item.icon}</span>
              {item.label}
              <span className={styles.soon}>Soon</span>
            </span>
          );
        })}

      <div className={styles.help}>
        <h3>Need help?</h3>
        <p>Hunar Bot can post a request or check a job for you.</p>
        <span className={styles.helpLink}>Coming soon →</span>
      </div>
    </nav>
  );

  return (
    <div className={styles.shell}>
      {/* Desktop sidebar */}
      <aside className={styles.sidebarWrap}>{sidebar}</aside>

      {/* Mobile drawer */}
      {drawerOpen && (
        <div className={styles.drawerOverlay} onClick={() => setDrawerOpen(false)}>
          <div className={styles.drawer} onClick={(e) => e.stopPropagation()}>
            {sidebar}
          </div>
        </div>
      )}

      <div className={styles.main}>
        <header className={styles.topbar}>
          <button
            type="button"
            className={styles.menuButton}
            onClick={() => setDrawerOpen(true)}
            aria-label="Open navigation"
          >
            <IconMenu />
          </button>

          <form className={styles.searchBox} onSubmit={handleSearch} role="search">
            <span className={styles.searchIcon}>
              <IconSearch width={15} height={15} />
            </span>
            <input
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Search open requests…"
              aria-label="Search open requests"
            />
          </form>

          {creditBalance !== undefined && (
            <div className={styles.creditChip}>
              <Coin value={creditBalance} />
              <span className={styles.creditLabel}>credits</span>
            </div>
          )}

          <div className={styles.userChipWrap} ref={menuRef}>
            <button
              type="button"
              className={styles.userChip}
              onClick={() => setMenuOpen((v) => !v)}
              aria-haspopup="menu"
              aria-expanded={menuOpen}
            >
              <span className={styles.avatar}>{initials}</span>
              <span className={styles.userName}>{user?.fullName ?? "Account"}</span>
              <span className={styles.chevron}>
                <IconChevronDown width={12} height={12} />
              </span>
            </button>

            {menuOpen && (
              <div className={styles.userMenu} role="menu">
                <div className={styles.userMenuHeader}>
                  <p className={styles.userMenuName}>{user?.fullName}</p>
                  <p className={styles.userMenuEmail}>{user?.email}</p>
                </div>
                <button type="button" className={styles.userMenuItem} role="menuitem" onClick={logout}>
                  <IconLogout width={15} height={15} />
                  Log out
                </button>
              </div>
            )}
          </div>
        </header>

        <main className={styles.content}>
          <h1 className={styles.pageTitle}>{title}</h1>
          {subtitle && <p className={styles.pageSubtitle}>{subtitle}</p>}
          {children}
        </main>
      </div>
    </div>
  );
}
