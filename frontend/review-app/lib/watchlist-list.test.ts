import { describe, expect, it } from "vitest";

import {
  countActiveWatchlistFilters,
  filterAndSortWatchlist,
  parseWatchlistFilters,
  watchlistListHref,
} from "@/lib/watchlist-list";
import type { WatchlistModel } from "@/types/models";

const entries: WatchlistModel[] = [
  {
    id: 1,
    userId: 7,
    itemId: 11,
    createdAt: "2025-01-03T00:00:00Z",
    item: {
      name: "Dune",
      releaseDate: "2021-10-22T00:00:00Z",
      categoryId: 1,
      categoryName: "Movies",
      averageRating: 4.5,
      reviewCount: 2,
    },
  },
  {
    id: 2,
    userId: 7,
    itemId: 12,
    createdAt: "2025-01-02T00:00:00Z",
    item: {
      name: "Untitled",
      releaseDate: "2030-01-01T00:00:00Z",
      categoryId: 1,
      categoryName: "Movies",
      averageRating: 3.5,
      reviewCount: 1,
    },
  },
  {
    id: 3,
    userId: 7,
    itemId: 13,
    createdAt: "2025-01-01T00:00:00Z",
    item: {
      name: "Book",
      releaseDate: null,
      categoryId: 2,
      categoryName: "Books",
      averageRating: 5,
      reviewCount: 0,
    },
  },
];

const noFilters = parseWatchlistFilters({});

describe("parseWatchlistFilters", () => {
  it("falls back safely for invalid query values", () => {
    expect(
      parseWatchlistFilters({
        categoryId: "-1",
        release: "unknown",
        reviewed: "unknown",
        sort: "unknown",
      })
    ).toEqual(noFilters);
  });
});

describe("filterAndSortWatchlist", () => {
  it("filters by category, release state, and whether the user reviewed it", () => {
    const result = filterAndSortWatchlist(
      entries,
      new Set([11]),
      {
        ...noFilters,
        categoryId: 1,
        release: "released",
        reviewed: "reviewed",
      },
      new Date("2026-01-01T00:00:00Z")
    );

    expect(result.map((entry) => entry.itemId)).toEqual([11]);
  });

  it("searches the saved item's name without case sensitivity", () => {
    expect(
      filterAndSortWatchlist(entries, new Set(), {
        ...noFilters,
        search: "dune",
      }).map((entry) => entry.itemId)
    ).toEqual([11]);
    expect(
      filterAndSortWatchlist(entries, new Set(), {
        ...noFilters,
        search: "missing",
      })
    ).toEqual([]);
  });

  it("sorts by rating and keeps unknown release dates last", () => {
    const byRating = filterAndSortWatchlist(entries, new Set(), {
      ...noFilters,
      sort: "rating-highest",
    });
    const byRelease = filterAndSortWatchlist(entries, new Set(), {
      ...noFilters,
      sort: "release-soonest",
    });

    expect(byRating.map((entry) => entry.itemId)).toEqual([13, 11, 12]);
    expect(byRelease.map((entry) => entry.itemId)).toEqual([11, 12, 13]);
  });
});

describe("watchlistListHref", () => {
  it("keeps the default sort and the empty filters out of the URL", () => {
    expect(watchlistListHref("added-newest", noFilters)).toBe("/watchlist");
  });

  it("writes every active value, search included", () => {
    expect(
      watchlistListHref("rating-highest", {
        categoryId: 2,
        release: "released",
        reviewed: "not-reviewed",
        sort: "rating-highest",
        search: "dune",
      })
    ).toBe(
      "/watchlist?sort=rating-highest&categoryId=2&release=released&reviewed=not-reviewed&q=dune"
    );
  });
});

describe("countActiveWatchlistFilters", () => {
  it("counts filters but not the sort", () => {
    expect(countActiveWatchlistFilters(noFilters)).toBe(0);
    expect(
      countActiveWatchlistFilters({
        ...noFilters,
        sort: "rating-highest",
      })
    ).toBe(0);
    expect(
      countActiveWatchlistFilters({
        ...noFilters,
        categoryId: 2,
        release: "unreleased",
        reviewed: "reviewed",
      })
    ).toBe(3);
  });
});
