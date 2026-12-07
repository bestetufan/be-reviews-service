"use client";

import Link from "next/link";
import { useEffect, useRef } from "react";

import {
  WATCHLIST_SORT_LABELS,
  watchlistListHref,
  type WatchlistFilters,
  type WatchlistSort,
} from "@/lib/watchlist-list";
import ListSearch from "./list-search";

type WatchlistToolbarProps = {
  sort: WatchlistSort;
  filters: WatchlistFilters;
  categories: { id: number; name: string }[];
  activeFilterCount: number;
};

const SORT_OPTIONS = Object.keys(WATCHLIST_SORT_LABELS) as WatchlistSort[];

/**
 * The same two independent controls as the My reviews toolbar: "Sort" only
 * reorders the list and "Filter" only changes the category/release/review
 * selection. Both write the query string, so the server component keeps the
 * URL as the only source of truth.
 */
export default function WatchlistToolbar({
  sort,
  filters,
  categories,
  activeFilterCount,
}: WatchlistToolbarProps) {
  const sortPanel = useRef<HTMLDetailsElement>(null);
  const filterPanel = useRef<HTMLDetailsElement>(null);

  function closePanels() {
    if (sortPanel.current) {
      sortPanel.current.open = false;
    }
    if (filterPanel.current) {
      filterPanel.current.open = false;
    }
  }

  useEffect(() => {
    function handlePointerDown(event: PointerEvent) {
      const target = event.target;
      if (!(target instanceof Node)) {
        return;
      }

      for (const panel of [sortPanel.current, filterPanel.current]) {
        if (panel?.open && !panel.contains(target)) {
          panel.open = false;
        }
      }
    }

    document.addEventListener("pointerdown", handlePointerDown);
    return () => document.removeEventListener("pointerdown", handlePointerDown);
  }, []);

  const optionClassName = (active: boolean) =>
    `block rounded-xl px-3 py-2 text-sm font-semibold ${
      active
        ? "bg-ink text-paper dark:bg-paper dark:text-ink"
        : "text-ink-2 hover:bg-white/70 hover:text-ink dark:text-paper/70 dark:hover:bg-night-2 dark:hover:text-paper"
    }`;

  const clearedFilters: WatchlistFilters = {
    release: "all",
    reviewed: "all",
    sort,
    search: filters.search,
  };

  const searchHidden = {
    sort: sort !== "added-newest" ? sort : undefined,
    categoryId:
      filters.categoryId !== undefined ? String(filters.categoryId) : undefined,
    release: filters.release !== "all" ? filters.release : undefined,
    reviewed: filters.reviewed !== "all" ? filters.reviewed : undefined,
  };

  return (
    <div className="flex flex-wrap items-center gap-2">
      <details ref={sortPanel} className="relative">
        <summary className="btn btn-ghost cursor-pointer list-none [&::-webkit-details-marker]:hidden">
          Sort: {WATCHLIST_SORT_LABELS[sort]}
        </summary>
        <div className="popover absolute right-0 z-20 mt-2 w-64 p-2">
          {SORT_OPTIONS.map((option) => (
            <Link
              key={option}
              href={watchlistListHref(option, filters)}
              onClick={closePanels}
              aria-current={sort === option ? "true" : undefined}
              className={optionClassName(sort === option)}
            >
              {WATCHLIST_SORT_LABELS[option]}
            </Link>
          ))}
        </div>
      </details>

      <details ref={filterPanel} className="relative">
        <summary className="btn btn-ghost cursor-pointer list-none [&::-webkit-details-marker]:hidden">
          Filter
          {activeFilterCount > 0 ? (
            <span className="rounded-full bg-tomato px-2 py-0.5 text-[0.65rem] font-bold text-white">
              {activeFilterCount}
            </span>
          ) : null}
        </summary>
        <div className="popover absolute right-0 z-20 mt-2 w-72 max-w-[calc(100vw-2rem)] space-y-3 p-4">
          <form
            key={`${sort}|${filters.categoryId}|${filters.release}|${filters.reviewed}|${filters.search}`}
            action="/watchlist"
            method="get"
            onSubmit={closePanels}
            className="space-y-3"
          >
            {sort !== "added-newest" ? (
              <input type="hidden" name="sort" value={sort} />
            ) : null}
            {filters.search ? (
              <input type="hidden" name="q" value={filters.search} />
            ) : null}

            <div>
              <label htmlFor="watchlist-filter-category" className="label">
                Category
              </label>
              <select
                id="watchlist-filter-category"
                name="categoryId"
                defaultValue={
                  filters.categoryId !== undefined
                    ? String(filters.categoryId)
                    : ""
                }
                className="input text-sm"
              >
                <option value="">All categories</option>
                {categories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label htmlFor="watchlist-filter-release" className="label">
                Release
              </label>
              <select
                id="watchlist-filter-release"
                name="release"
                defaultValue={filters.release}
                className="input text-sm"
              >
                <option value="all">All release dates</option>
                <option value="released">Released</option>
                <option value="unreleased">Unreleased or unknown</option>
              </select>
            </div>

            <div>
              <label htmlFor="watchlist-filter-reviewed" className="label">
                Review status
              </label>
              <select
                id="watchlist-filter-reviewed"
                name="reviewed"
                defaultValue={filters.reviewed}
                className="input text-sm"
              >
                <option value="all">All items</option>
                <option value="reviewed">Reviewed</option>
                <option value="not-reviewed">Not reviewed</option>
              </select>
            </div>

            <div className="flex flex-wrap items-center gap-2 pt-1">
              <button type="submit" className="btn btn-primary flex-1">
                Apply filters
              </button>
              {activeFilterCount > 0 ? (
                <Link
                  href={watchlistListHref(sort, clearedFilters)}
                  onClick={closePanels}
                  className="btn btn-ghost"
                >
                  Clear
                </Link>
              ) : null}
            </div>
          </form>
        </div>
      </details>

      <ListSearch
        action="/watchlist"
        defaultValue={filters.search}
        hidden={searchHidden}
        label="Search your watchlist"
        placeholder="Search watchlist…"
      />
    </div>
  );
}
