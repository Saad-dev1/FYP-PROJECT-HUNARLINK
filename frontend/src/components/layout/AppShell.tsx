import { useEffect, useRef, useState, type FormEvent, type ReactNode } from "react";
import { getCreditBalance } from "../../api/profileApi";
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
  IconUser,
  IconMail,
  IconWallet,
} from "./icons";
import styles from "./AppShell.module.css";

/** Which sidebar item is highlighted. Matches the labels below. */
export type NavKey = "Dashboard" | "Explore" | "Post request" | "My jobs" | "Profile" | "Wallet" | "Messages";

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

  // Pages that already loaded the balance pass it in; every other page
  // fetches it here so the credit chip is always in the top bar.
  const [fetchedBalance, setFetchedBalance] = useState<number | undefined>(undefined);
  const balance = creditBalance ?? fetchedBalance;

  useEffect(() => {
    if (creditBalance !== undefined) return;
    let cancelled = false;
    getCreditBalance()
      .then((value) => {
        if (!cancelled) setFetchedBalance(value);
      })
      .catch(() => {
        // The chip is a convenience; the page itself still works without it.
      });
    return () => {
      cancelled = true;
    };
  }, [creditBalance]);

  const [drawerOpen, setDrawerOpen] = useState(false);
  const [menuOpen, setMenuOpen] = useState(false);
  const [search, setSearch] = useState("");
  const menuRef = useRef<HTMLDivElement>(null);
  const searchRef = useRef<HTMLInputElement>(null);

  // Ctrl/Cmd + K jumps straight to the search box from anywhere.
  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
        event.preventDefault();
        searchRef.current?.focus();
        searchRef.current?.select();
      }
    }
    document.addEventListener("keydown", onKeyDown);
    return () => document.removeEventListener("keydown", onKeyDown);
  }, []);

  // Built screens link out; the rest are visibly present but flagged "Soon"
  // so the shell reads as the real app without pretending unfinished sections work.
  const navItems: NavItem[] = [
    { label: "Dashboard", icon: <IconGrid />, to: dashboardPathForRole(user?.role ?? "Member") },
    { label: "Explore", icon: <IconCompass />, to: "/explore" },
    { label: "Post request", icon: <IconPlus />, to: "/requests/new" },
    { label: "My jobs", icon: <IconBriefcase />, to: "/jobs" },
    { label: "Messages", icon: <IconMail />, to: "/messages" },
    { label: "Profile", icon: <IconUser />, to: "/profile" },
    { label: "Wallet", icon: <IconWallet />, to: "/wallet" },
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
      <Link to={dashboardPathForRole(user?.role ?? "Member")} className={styles.logo}>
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

      <p className={styles.copyright}>© {new Date().getFullYear()} HunarLink</p>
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
              ref={searchRef}
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Search open requests…"
              aria-label="Search open requests"
            />
            <kbd className={styles.kbd} aria-hidden="true">
              Ctrl K
            </kbd>
          </form>

          {balance !== undefined && (
            <Link to="/wallet" className={styles.creditChip} aria-label="Open your wallet">
              <Coin value={balance} />
              <span className={styles.creditLabel}>credits</span>
            </Link>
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
                <Link
                  to="/profile"
                  className={`${styles.userMenuItem} ${styles.userMenuLink}`}
                  role="menuitem"
                  onClick={() => setMenuOpen(false)}
                >
                  <IconUser width={15} height={15} />
                  My profile &amp; skills
                </Link>
                <button type="button" className={styles.userMenuItem} role="menuitem" onClick={logout}>
                  <IconLogout width={15} height={15} />
                  Log out
                </button>
              </div>
            )}
          </div>
        </header>

        <main className={styles.content}>
          <div className={styles.contentInner}>
            <h1 className={styles.pageTitle}>{title}</h1>
            {subtitle && <p className={styles.pageSubtitle}>{subtitle}</p>}
            {children}
          </div>
        </main>
      </div>
    </div>
  );
}
