import { matchesListSearch, parseListSearch } from "@/lib/list-search";
import type { WatchlistModel } from "@/types/models";

export type WatchlistSort =
  | "added-newest"
  | "added-oldest"
  | "release-soonest"
  | "release-latest"
  | "rating-highest"
  | "rating-lowest";

export type WatchlistFilters = {
  categoryId?: number;
  release: "all" | "released" | "unreleased";
  reviewed: "all" | "reviewed" | "not-reviewed";
  sort: WatchlistSort;
  /** Free-text search over the saved item's name and description. */
  search?: string;
};

const SORT_OPTIONS: WatchlistSort[] = [
  "added-newest",
  "added-oldest",
  "release-soonest",
  "release-latest",
  "rating-highest",
  "rating-lowest",
];

/** The first screenful of saved items; the rest arrive as the reader scrolls. */
export const WATCHLIST_BATCH_SIZE = 12;

export const WATCHLIST_SORT_LABELS: Record<WatchlistSort, string> = {
  "added-newest": "Recently added",
  "added-oldest": "Added earliest",
  "release-soonest": "Release date (soonest)",
  "release-latest": "Release date (latest)",
  "rating-highest": "Rating (highest)",
  "rating-lowest": "Rating (lowest)",
};

export function parseWatchlistFilters(values: {
  categoryId?: string;
  release?: string;
  reviewed?: string;
  sort?: string;
  q?: string;
}): WatchlistFilters {
  const parsedCategoryId = Number(values.categoryId);
  const categoryId =
    Number.isInteger(parsedCategoryId) && parsedCategoryId > 0
      ? parsedCategoryId
      : undefined;

  const release =
    values.release === "released" || values.release === "unreleased"
      ? values.release
      : "all";
  const reviewed =
    values.reviewed === "reviewed" || values.reviewed === "not-reviewed"
      ? values.reviewed
      : "all";
  const sort =
    values.sort && SORT_OPTIONS.includes(values.sort as WatchlistSort)
      ? (values.sort as WatchlistSort)
      : "added-newest";

  return {
    categoryId,
    release,
    reviewed,
    sort,
    search: parseListSearch(values.q),
  };
}

/** Sort is a separate control: only the three filter fields count as filters. */
export function countActiveWatchlistFilters(filters: WatchlistFilters): number {
  return [
    filters.categoryId !== undefined,
    filters.release !== "all",
    filters.reviewed !== "all",
  ].filter(Boolean).length;
}

/** The canonical watchlist URL; the default sort stays out of the query string. */
export function watchlistListHref(
  sort: WatchlistSort,
  filters: WatchlistFilters
): string {
  const params = new URLSearchParams();

  if (sort !== "added-newest") {
    params.set("sort", sort);
  }
  if (filters.categoryId !== undefined) {
    params.set("categoryId", String(filters.categoryId));
  }
  if (filters.release !== "all") {
    params.set("release", filters.release);
  }
  if (filters.reviewed !== "all") {
    params.set("reviewed", filters.reviewed);
  }
  if (filters.search !== undefined) {
    params.set("q", filters.search);
  }

  const query = params.toString();
  return query ? `/watchlist?${query}` : "/watchlist";
}

function timestamp(value?: string | null): number | undefined {
  if (!value) {
    return undefined;
  }
  const parsed = Date.parse(value);
  return Number.isFinite(parsed) ? parsed : undefined;
}

function compareNames(left: WatchlistModel, right: WatchlistModel): number {
  return (left.item?.name ?? "").localeCompare(right.item?.name ?? "");
}

export function filterAndSortWatchlist(
  entries: WatchlistModel[],
  reviewedItemIds: ReadonlySet<number>,
  filters: WatchlistFilters,
  now = new Date()
): WatchlistModel[] {
  const nowTime = now.getTime();
  const matching = entries.filter((entry) => {
    if (
      filters.categoryId !== undefined &&
      entry.item?.categoryId !== filters.categoryId
    ) {
      return false;
    }

    if (
      !matchesListSearch(
        [entry.item?.name, entry.item?.description, entry.item?.categoryName],
        filters.search
      )
    ) {
      return false;
    }

    const releaseTime = timestamp(entry.item?.releaseDate);
    const isReleased = releaseTime !== undefined && releaseTime <= nowTime;
    if (
      filters.release === "released" && !isReleased ||
      filters.release === "unreleased" && isReleased
    ) {
      return false;
    }

    const isReviewed = reviewedItemIds.has(entry.itemId);
    if (
      filters.reviewed === "reviewed" && !isReviewed ||
      filters.reviewed === "not-reviewed" && isReviewed
    ) {
      return false;
    }

    return true;
  });

  return matching.sort((left, right) => {
    let difference = 0;
    if (filters.sort === "added-newest" || filters.sort === "added-oldest") {
      difference =
        (timestamp(left.createdAt) ?? 0) - (timestamp(right.createdAt) ?? 0);
      if (filters.sort === "added-newest") {
        difference = -difference;
      }
    } else if (
      filters.sort === "release-soonest" ||
      filters.sort === "release-latest"
    ) {
      const leftDate = timestamp(left.item?.releaseDate);
      const rightDate = timestamp(right.item?.releaseDate);
      if (leftDate === undefined || rightDate === undefined) {
        if (leftDate !== rightDate) {
          return leftDate === undefined ? 1 : -1;
        }
      } else {
        difference =
          filters.sort === "release-soonest"
            ? leftDate - rightDate
            : rightDate - leftDate;
      }
    } else {
      difference =
        (left.item?.averageRating ?? 0) - (right.item?.averageRating ?? 0);
      if (filters.sort === "rating-highest") {
        difference = -difference;
      }
    }

    return difference || compareNames(left, right) || left.id - right.id;
  });
}
