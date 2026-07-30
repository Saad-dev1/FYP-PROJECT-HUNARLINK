import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useLocation } from "react-router-dom";
import { AppShell } from "../../../components/layout/AppShell";
import { Coin } from "../../../components/ui/Coin";
import { Chip } from "../../../components/ui/Chip";
import { IconFilter, IconSearch } from "../../../components/layout/icons";
import { getExploreFilters, getExploreRequests } from "../../../api/exploreApi";
import { extractErrorMessage } from "../../../api/httpClient";
import { timeAgo } from "../../../utils/formatTime";
import type { ExploreFilters, ExploreRequest } from "../../../types/explore";
import styles from "./ExplorePage.module.css";

const DEFAULT_CEILING = 200;

interface LocationState {
  search?: string;
}

export function ExplorePage() {
  const routerLocation = useLocation();
  const initialSearch = (routerLocation.state as LocationState | null)?.search ?? "";

  const [filters, setFilters] = useState<ExploreFilters>({ categories: [], locations: [] });
  const [requests, setRequests] = useState<ExploreRequest[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const [locationId, setLocationId] = useState<string | undefined>(undefined);
  const [categoryId, setCategoryId] = useState<string | undefined>(undefined);
  const [maxCredits, setMaxCredits] = useState<number | undefined>(undefined);
  const [search, setSearch] = useState(initialSearch);
  const [debouncedSearch, setDebouncedSearch] = useState(initialSearch);

  // Stable slider ceiling, set from the highest budget seen on the first load
  // so dragging the slider doesn't rescale as results change.
  const ceilingRef = useRef(DEFAULT_CEILING);
  const [ceiling, setCeiling] = useState(DEFAULT_CEILING);

  // Keep the search box in sync when the topbar search hands off a new term
  // while we're already on Explore (a fresh navigation, so no remount fires).
  const navSearch = (routerLocation.state as LocationState | null)?.search;
  useEffect(() => {
    if (navSearch !== undefined) setSearch(navSearch);
  }, [navSearch]);

  // Load the filter options once.
  useEffect(() => {
    let cancelled = false;
    getExploreFilters()
      .then((result) => {
        if (!cancelled) setFilters(result);
      })
      .catch(() => {
        /* Filter panel degrades to the area/search controls if this fails; requests still load. */
      });
    return () => {
      cancelled = true;
    };
  }, []);

  // Debounce the free-text search so we don't fire a request per keystroke.
  useEffect(() => {
    const timer = setTimeout(() => setDebouncedSearch(search), 300);
    return () => clearTimeout(timer);
  }, [search]);

  const loadRequests = useCallback(async () => {
    setIsLoading(true);
    setError(null);
    try {
      const result = await getExploreRequests({ locationId, categoryId, maxCredits, search: debouncedSearch });
      setRequests(result);

      if (ceilingRef.current === DEFAULT_CEILING && result.length > 0) {
        const maxBudget = Math.max(...result.map((r) => r.creditBudget), DEFAULT_CEILING);
        const rounded = Math.ceil(maxBudget / 10) * 10;
        ceilingRef.current = rounded;
        setCeiling(rounded);
      }
    } catch (err) {
      setError(extractErrorMessage(err));
    } finally {
      setIsLoading(false);
    }
  }, [locationId, categoryId, maxCredits, debouncedSearch]);

  useEffect(() => {
    void loadRequests();
  }, [loadRequests]);

  const hasActiveFilters = useMemo(
    () => Boolean(locationId || categoryId || maxCredits !== undefined || debouncedSearch.trim()),
    [locationId, categoryId, maxCredits, debouncedSearch]
  );

  function clearFilters() {
    setLocationId(undefined);
    setCategoryId(undefined);
    setMaxCredits(undefined);
    setSearch("");
  }

  return (
    <AppShell
      active="Explore"
      title="Explore open requests"
      subtitle="Filtered by predefined demo areas — no live GPS."
    >
      <div className={styles.grid}>
        {/* ---------- Results ---------- */}
        <div className={styles.results}>
          <div className={styles.resultsHeader}>
            <p className={styles.resultCount}>
              {isLoading ? "Loading…" : `${requests.length} open ${requests.length === 1 ? "request" : "requests"}`}
            </p>
            {hasActiveFilters && !isLoading && (
              <button type="button" className={styles.clearButton} onClick={clearFilters}>
                Clear filters
              </button>
            )}
          </div>

          {isLoading && (
            <div aria-hidden="true">
              {Array.from({ length: 3 }).map((_, i) => (
                <div key={i} className={`${styles.card} ${styles.skeleton}`} style={{ height: 128 }} />
              ))}
            </div>
          )}

          {!isLoading && error && (
            <div className={styles.errorState} role="alert">
              <p>{error}</p>
              <button type="button" className={styles.retryButton} onClick={() => void loadRequests()}>
                Try again
              </button>
            </div>
          )}

          {!isLoading && !error && requests.length === 0 && (
            <div className={styles.emptyCard}>
              <p className={styles.emptyTitle}>No open requests match your filters.</p>
              <p className={styles.emptyText}>Try widening the area, category, or budget.</p>
              {hasActiveFilters && (
                <button type="button" className={styles.clearButton} onClick={clearFilters}>
                  Clear filters
                </button>
              )}
            </div>
          )}

          {!isLoading &&
            !error &&
            requests.map((request) => (
              <article key={request.id} className={`${styles.card} ${styles.requestCard}`}>
                <div className={styles.requestBody}>
                  <h3 className={styles.requestTitle}>{request.title}</h3>
                  <p className={styles.requestDesc}>{request.description}</p>
                  <div className={styles.chipRow}>
                    <Chip as="span" tone="skill">
                      {request.area}
                    </Chip>
                    <Chip as="span" tone="muted">
                      {request.category}
                    </Chip>
                    <Chip as="span" tone="muted">
                      {request.bidCount === 0
                        ? "No bids yet"
                        : `${request.bidCount} ${request.bidCount === 1 ? "bid" : "bids"}`}
                    </Chip>
                    <span className={styles.postedAt}>{timeAgo(request.createdAtUtc)}</span>
                  </div>
                </div>
                <div className={styles.requestAside}>
                  <Coin value={request.creditBudget} size="lg" />
                  <button type="button" className={styles.bidButton} disabled title="Bidding opens in a later release">
                    Place bid
                  </button>
                  <span className={styles.bidSoon}>Bidding soon</span>
                </div>
              </article>
            ))}
        </div>

        {/* ---------- Filter panel ---------- */}
        <aside className={styles.filterPanel}>
          <div className={styles.filterHeader}>
            <IconFilter width={15} height={15} />
            <h2 className={styles.filterTitle}>Filters</h2>
          </div>

          <div className={styles.field}>
            <label className={styles.label} htmlFor="explore-search">
              Search
            </label>
            <div className={styles.searchField}>
              <span className={styles.searchIcon}>
                <IconSearch width={14} height={14} />
              </span>
              <input
                id="explore-search"
                className={styles.searchInput}
                value={search}
                onChange={(e) => setSearch(e.target.value)}
                placeholder="e.g. tutoring, tap, logo"
              />
            </div>
          </div>

          <div className={styles.field}>
            <label className={styles.label} htmlFor="explore-area">
              Area
            </label>
            <select
              id="explore-area"
              className={styles.select}
              value={locationId ?? ""}
              onChange={(e) => setLocationId(e.target.value || undefined)}
            >
              <option value="">All areas</option>
              {filters.locations.map((location) => (
                <option key={location.id} value={location.id}>
                  {location.areaName}
                  {location.city ? `, ${location.city}` : ""}
                </option>
              ))}
            </select>
          </div>

          <div className={styles.field}>
            <span className={styles.label}>Category</span>
            <div className={styles.chipColumn}>
              <Chip tone={categoryId === undefined ? "skill" : "muted"} selected={categoryId === undefined} onClick={() => setCategoryId(undefined)}>
                All categories
              </Chip>
              {filters.categories.map((category) => {
                const selected = categoryId === category.id;
                return (
                  <Chip
                    key={category.id}
                    tone={selected ? "skill" : "muted"}
                    selected={selected}
                    onClick={() => setCategoryId(selected ? undefined : category.id)}
                  >
                    {category.name}
                  </Chip>
                );
              })}
            </div>
          </div>

          <div className={styles.field} style={{ marginBottom: 0 }}>
            <label className={styles.label} htmlFor="explore-budget">
              Max credits — {maxCredits === undefined ? "any" : `up to ${maxCredits}`}
            </label>
            <input
              id="explore-budget"
              className={styles.slider}
              type="range"
              min={0}
              max={ceiling}
              step={5}
              value={maxCredits ?? ceiling}
              onChange={(e) => {
                const value = Number(e.target.value);
                setMaxCredits(value >= ceiling ? undefined : value);
              }}
            />
          </div>
        </aside>
      </div>
    </AppShell>
  );
}
