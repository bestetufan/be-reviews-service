"use client";

import Link from "next/link";
import { useEffect, useRef } from "react";

import { pluralize } from "@/lib/format";
import {
  REVIEW_SORT_LABELS,
  REVIEW_SORT_OPTIONS,
  reviewListHref,
  type ReviewFilters,
  type ReviewFilterOptions,
  type ReviewSort,
} from "@/lib/review-list";
import ListSearch from "./list-search";

type ReviewToolbarProps = {
  sort: ReviewSort;
  filters: ReviewFilters;
  options: ReviewFilterOptions;
  activeFilterCount: number;
};

/**
 * Two independent controls: "Sort" only changes the order (review date or
 * item release date, newest or oldest) and "Filter" only changes the
 * category/year/rating selection. Both write the query string through plain
 * links and a GET form, so the server component keeps the URL as the only
 * source of truth and no client state can drift from it.
 *
 * Native `<details>` keeps its open state across client navigation, so the
 * panels close themselves after a choice and when a pointer lands outside
 * them. Otherwise the sort menu would stay open after the list already
 * re-ordered.
 */
export default function ReviewToolbar({
  sort,
  filters,
  options,
  activeFilterCount,
}: ReviewToolbarProps) {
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

  const searchHidden = {
    sort: sort !== "review-newest" ? sort : undefined,
    categoryId:
      filters.categoryId !== undefined ? String(filters.categoryId) : undefined,
    year: filters.year,
    rating: filters.rating !== undefined ? String(filters.rating) : undefined,
  };

  return (
    <div className="flex flex-wrap items-center gap-2">
      <details ref={sortPanel} className="relative">
        <summary className="btn btn-ghost cursor-pointer list-none [&::-webkit-details-marker]:hidden">
          Sort: {REVIEW_SORT_LABELS[sort]}
        </summary>
        <div className="popover absolute right-0 z-20 mt-2 w-56 p-2">
          {REVIEW_SORT_OPTIONS.map((option) => (
            <Link
              key={option}
              href={reviewListHref(option, filters)}
              onClick={closePanels}
              aria-current={sort === option ? "true" : undefined}
              className={optionClassName(sort === option)}
            >
              {REVIEW_SORT_LABELS[option]}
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
            key={`${sort}|${filters.categoryId}|${filters.year}|${filters.rating}|${filters.search}`}
            action="/reviews"
            method="get"
            onSubmit={closePanels}
            className="space-y-3"
          >
            {sort !== "review-newest" ? (
              <input type="hidden" name="sort" value={sort} />
            ) : null}
            {filters.search ? (
              <input type="hidden" name="q" value={filters.search} />
            ) : null}

            <div>
              <label htmlFor="review-category" className="label">
                Category
              </label>
              <select
                id="review-category"
                name="categoryId"
                defaultValue={
                  filters.categoryId !== undefined
                    ? String(filters.categoryId)
                    : ""
                }
                className="input text-sm"
              >
                <option value="">All categories</option>
                {options.categories.map((category) => (
                  <option key={category.id} value={category.id}>
                    {category.name}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label htmlFor="review-year" className="label">
                Review year
              </label>
              <select
                id="review-year"
                name="year"
                defaultValue={filters.year ?? ""}
                className="input text-sm"
              >
                <option value="">All years</option>
                {options.years.map((year) => (
                  <option key={year} value={year}>
                    {year}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label htmlFor="review-rating" className="label">
                Rating
              </label>
              <select
                id="review-rating"
                name="rating"
                defaultValue={
                  filters.rating !== undefined ? String(filters.rating) : ""
                }
                className="input text-sm"
              >
                <option value="">All ratings</option>
                {options.ratings.map((rating) => (
                  <option key={rating} value={rating}>
                    {rating} {pluralize(rating, "star")}
                  </option>
                ))}
              </select>
            </div>

            <div className="flex flex-wrap items-center gap-2 pt-1">
              <button type="submit" className="btn btn-primary flex-1">
                Apply filters
              </button>
              {activeFilterCount > 0 ? (
                <Link
                  href={reviewListHref(sort, { search: filters.search })}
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
        action="/reviews"
        defaultValue={filters.search}
        hidden={searchHidden}
        label="Search your reviews"
        placeholder="Search reviews…"
      />
    </div>
  );
}
