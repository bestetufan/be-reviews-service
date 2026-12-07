import { formatYear } from "@/lib/format";
import { matchesListSearch, parseListSearch } from "@/lib/list-search";
import type { ItemModel, ReviewModel } from "@/types/models";

export type ReviewSort =
  | "review-newest"
  | "review-oldest"
  | "release-newest"
  | "release-oldest";

/** A review together with the item it belongs to, as the My reviews page shows it. */
export type ReviewListItem = {
  review: ReviewModel;
  item: ItemModel | null;
};

export type ReviewFilters = {
  categoryId?: number;
  year?: string;
  rating?: number;
  /** Free-text search over the review title, its text and the item's name. */
  search?: string;
};

export type ReviewFilterOptions = {
  categories: { id: number; name: string }[];
  years: string[];
  ratings: number[];
};

const DEFAULT_SORT: ReviewSort = "review-newest";

/** The first screenful of reviews; the rest arrive as the reader scrolls. */
export const REVIEW_BATCH_SIZE = 9;

export const REVIEW_SORT_OPTIONS: ReviewSort[] = [
  "review-newest",
  "review-oldest",
  "release-newest",
  "release-oldest",
];

export const REVIEW_SORT_LABELS: Record<ReviewSort, string> = {
  "review-newest": "Newest review",
  "review-oldest": "Oldest review",
  "release-newest": "Newest release",
  "release-oldest": "Oldest release",
};

/** The URL owns the sort; an unknown value falls back to the newest-review default. */
export function parseReviewSort(value?: string): ReviewSort {
  return value && REVIEW_SORT_OPTIONS.includes(value as ReviewSort)
    ? (value as ReviewSort)
    : DEFAULT_SORT;
}

/** Keeps only complete, in-range filter values so a stale or hand-edited URL cannot break the list. */
export function parseReviewFilters(values: {
  categoryId?: string;
  year?: string;
  rating?: string;
  q?: string;
}): ReviewFilters {
  const parsedCategoryId = Number(values.categoryId);
  const categoryId =
    Number.isInteger(parsedCategoryId) && parsedCategoryId > 0
      ? parsedCategoryId
      : undefined;

  const year = /^\d{4}$/.test(values.year ?? "") ? values.year : undefined;

  const parsedRating = Number(values.rating);
  const rating =
    Number.isInteger(parsedRating) && parsedRating >= 1 && parsedRating <= 5
      ? parsedRating
      : undefined;

  return { categoryId, year, rating, search: parseListSearch(values.q) };
}

/** The choices the filter panel offers, taken from the unfiltered list. */
export function reviewFilterOptions(
  items: ReviewListItem[]
): ReviewFilterOptions {
  const categories = new Map<number, string>();
  const years = new Set<string>();
  const ratings = new Set<number>();

  for (const { review, item } of items) {
    if (item) {
      categories.set(item.categoryId, item.categoryName);
    }

    const year = formatYear(review.createdAt);
    if (year) {
      years.add(year);
    }
    ratings.add(review.rating);
  }

  return {
    categories: [...categories]
      .map(([id, name]) => ({ id, name }))
      .sort((left, right) => left.name.localeCompare(right.name)),
    years: [...years].sort((left, right) => Number(right) - Number(left)),
    ratings: [...ratings].sort((left, right) => right - left),
  };
}

/** Every active filter has to match; an empty filter object returns the list untouched. */
export function filterReviewList(
  items: ReviewListItem[],
  filters: ReviewFilters
): ReviewListItem[] {
  return items.filter(({ review, item }) => {
    if (
      filters.categoryId !== undefined &&
      item?.categoryId !== filters.categoryId
    ) {
      return false;
    }
    if (filters.year !== undefined && formatYear(review.createdAt) !== filters.year) {
      return false;
    }
    if (filters.rating !== undefined && review.rating !== filters.rating) {
      return false;
    }
    if (
      !matchesListSearch(
        [review.title, review.review, item?.name, item?.categoryName],
        filters.search
      )
    ) {
      return false;
    }

    return true;
  });
}

function timeValue(value?: string | null): number | null {
  if (!value) {
    return null;
  }

  const time = new Date(value).getTime();
  return Number.isNaN(time) ? null : time;
}

/**
 * Sorts by the review's creation date or by the reviewed item's release date.
 * An item without a usable release date goes last in both directions, and the
 * review id breaks ties so the order stays stable. Newest-first puts the higher
 * id on top.
 */
export function sortReviewList(
  items: ReviewListItem[],
  sort: ReviewSort
): ReviewListItem[] {
  const byReleaseDate = sort.startsWith("release-");
  const ascending = sort.endsWith("oldest");

  return [...items].sort((left, right) => {
    let difference = 0;

    if (byReleaseDate) {
      const leftTime = timeValue(left.item?.releaseDate);
      const rightTime = timeValue(right.item?.releaseDate);

      if (leftTime === null && rightTime !== null) {
        return 1;
      }
      if (rightTime === null && leftTime !== null) {
        return -1;
      }
      if (leftTime !== null && rightTime !== null) {
        difference = leftTime - rightTime;
      }
    } else {
      const leftTime = timeValue(left.review.createdAt);
      const rightTime = timeValue(right.review.createdAt);

      if (leftTime !== null && rightTime !== null) {
        difference = leftTime - rightTime;
      }
    }

    if (difference !== 0) {
      return ascending ? difference : -difference;
    }

    return ascending
      ? left.review.id - right.review.id
      : right.review.id - left.review.id;
  });
}

export function countActiveReviewFilters(filters: ReviewFilters): number {
  return [filters.categoryId, filters.year, filters.rating].filter(
    (value) => value !== undefined
  ).length;
}

/**
 * The canonical My reviews URL; the newest-first default stays out of the query
 * string.
 */
export function reviewListHref(
  sort: ReviewSort,
  filters: ReviewFilters
): string {
  const params = new URLSearchParams();

  if (sort !== DEFAULT_SORT) {
    params.set("sort", sort);
  }
  if (filters.categoryId !== undefined) {
    params.set("categoryId", String(filters.categoryId));
  }
  if (filters.year !== undefined) {
    params.set("year", filters.year);
  }
  if (filters.rating !== undefined) {
    params.set("rating", String(filters.rating));
  }
  if (filters.search !== undefined) {
    params.set("q", filters.search);
  }

  const query = params.toString();
  return query ? `/reviews?${query}` : "/reviews";
}
