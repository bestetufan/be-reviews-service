import { describe, expect, it } from "vitest";

import {
  countActiveReviewFilters,
  filterReviewList,
  parseReviewFilters,
  parseReviewSort,
  reviewFilterOptions,
  reviewListHref,
  sortReviewList,
  type ReviewListItem,
} from "./review-list";
import type { ItemModel, ReviewModel } from "@/types/models";

function makeReview(overrides: Partial<ReviewModel> = {}): ReviewModel {
  return {
    id: 1,
    title: "A review",
    review: "Some text",
    rating: 4,
    createdAt: "2024-06-15T12:00:00+00:00",
    userId: 1,
    itemId: 10,
    ...overrides,
  };
}

function makeItem(overrides: Partial<ItemModel> = {}): ItemModel {
  return {
    id: 10,
    name: "Dune",
    genres: [],
    categoryId: 1,
    categoryName: "Movies",
    releaseDate: "2021-01-01T00:00:00+00:00",
    ...overrides,
  };
}

function makeListItem(
  review: Partial<ReviewModel> = {},
  item: Partial<ItemModel> | null = {}
): ReviewListItem {
  return {
    review: makeReview(review),
    item: item === null ? null : makeItem(item),
  };
}

describe("parseReviewSort", () => {
  it("defaults to the newest review", () => {
    expect(parseReviewSort(undefined)).toBe("review-newest");
    expect(parseReviewSort("something-else")).toBe("review-newest");
  });

  it("keeps every supported choice from the URL", () => {
    expect(parseReviewSort("review-oldest")).toBe("review-oldest");
    expect(parseReviewSort("release-newest")).toBe("release-newest");
    expect(parseReviewSort("release-oldest")).toBe("release-oldest");
  });
});

describe("parseReviewFilters", () => {
  it("keeps complete, in-range values", () => {
    expect(
      parseReviewFilters({
        categoryId: "3",
        year: "2024",
        rating: "5",
        q: "dune",
      })
    ).toEqual({ categoryId: 3, year: "2024", rating: 5, search: "dune" });
  });

  it("drops blank and out-of-range values", () => {
    expect(
      parseReviewFilters({ categoryId: "0", year: "24", rating: "6", q: "  " })
    ).toEqual({
      categoryId: undefined,
      year: undefined,
      rating: undefined,
      search: undefined,
    });
    expect(parseReviewFilters({})).toEqual({
      categoryId: undefined,
      year: undefined,
      rating: undefined,
      search: undefined,
    });
  });
});

describe("reviewListHref", () => {
  it("keeps the default sort out of the URL", () => {
    expect(reviewListHref("review-newest", {})).toBe("/reviews");
  });

  it("writes every active value, search included", () => {
    expect(
      reviewListHref("review-oldest", {
        categoryId: 2,
        year: "2024",
        rating: 5,
        search: "dune",
      })
    ).toBe(
      "/reviews?sort=review-oldest&categoryId=2&year=2024&rating=5&q=dune"
    );
  });
});

describe("reviewFilterOptions", () => {
  it("derives categories, review years and ratings from the unfiltered list", () => {
    const options = reviewFilterOptions([
      makeListItem({ createdAt: "2023-04-01T12:00:00+00:00", rating: 3 }, {
        categoryId: 2,
        categoryName: "Books",
      }),
      makeListItem({ createdAt: "2025-04-01T12:00:00+00:00", rating: 5 }, {
        categoryId: 1,
        categoryName: "Movies",
      }),
      makeListItem({ createdAt: "2024-04-01T12:00:00+00:00", rating: 5 }, {
        categoryId: 1,
        categoryName: "Movies",
      }),
    ]);

    expect(options.categories).toEqual([
      { id: 2, name: "Books" },
      { id: 1, name: "Movies" },
    ]);
    expect(options.years).toEqual(["2025", "2024", "2023"]);
    expect(options.ratings).toEqual([5, 3]);
  });
});

describe("filterReviewList", () => {
  const list = [
    makeListItem({ id: 1, rating: 4, createdAt: "2024-06-15T12:00:00+00:00" }, {
      categoryId: 1,
      categoryName: "Movies",
    }),
    makeListItem({ id: 2, rating: 5, createdAt: "2023-06-15T12:00:00+00:00" }, {
      categoryId: 2,
      categoryName: "Books",
    }),
  ];

  it("returns the list untouched when nothing is selected", () => {
    expect(filterReviewList(list, {})).toHaveLength(2);
  });

  it("matches category, review year and rating together", () => {
    expect(
      filterReviewList(list, { categoryId: 1, year: "2024", rating: 4 })
    ).toEqual([list[0]]);
    expect(
      filterReviewList(list, { categoryId: 2, year: "2024", rating: 4 })
    ).toEqual([]);
  });

  it("searches titles, review text and item names without case sensitivity", () => {
    expect(filterReviewList(list, { search: "DUNE" })).toHaveLength(2);
    expect(filterReviewList(list, { search: "some text" })).toHaveLength(2);
    expect(filterReviewList(list, { search: "nothing here" })).toEqual([]);
  });
});

describe("sortReviewList", () => {
  const list = [
    makeListItem({ id: 1, createdAt: "2023-06-15T12:00:00+00:00" }),
    makeListItem({ id: 3, createdAt: "2025-06-15T12:00:00+00:00" }),
    makeListItem({ id: 2, createdAt: "2024-06-15T12:00:00+00:00" }),
  ];

  it("puts the newest review first by default", () => {
    expect(
      sortReviewList(list, "review-newest").map(({ review }) => review.id)
    ).toEqual([3, 2, 1]);
  });

  it("reverses the order for the oldest review first", () => {
    expect(
      sortReviewList(list, "review-oldest").map(({ review }) => review.id)
    ).toEqual([1, 2, 3]);
  });

  it("falls back to the id when two reviews share a timestamp", () => {
    const tied = [
      makeListItem({ id: 1, createdAt: "2024-06-15T12:00:00+00:00" }),
      makeListItem({ id: 2, createdAt: "2024-06-15T12:00:00+00:00" }),
    ];

    expect(
      sortReviewList(tied, "review-newest").map(({ review }) => review.id)
    ).toEqual([2, 1]);
  });

  it("sorts by the item release date in both directions", () => {
    const byRelease = [
      makeListItem({ id: 1 }, { releaseDate: "2020-01-01T00:00:00+00:00" }),
      makeListItem({ id: 2 }, { releaseDate: "2024-01-01T00:00:00+00:00" }),
      makeListItem({ id: 3 }, { releaseDate: "2022-01-01T00:00:00+00:00" }),
    ];

    expect(
      sortReviewList(byRelease, "release-newest").map(({ review }) => review.id)
    ).toEqual([2, 3, 1]);
    expect(
      sortReviewList(byRelease, "release-oldest").map(({ review }) => review.id)
    ).toEqual([1, 3, 2]);
  });

  it("puts an item without a release date last in both directions", () => {
    const withoutDate = [
      makeListItem({ id: 1 }, { releaseDate: null }),
      makeListItem({ id: 2 }, { releaseDate: "2024-01-01T00:00:00+00:00" }),
      makeListItem({ id: 3 }, null),
    ];

    expect(
      sortReviewList(withoutDate, "release-newest").map(({ review }) => review.id)
    ).toEqual([2, 3, 1]);
    expect(
      sortReviewList(withoutDate, "release-oldest").map(({ review }) => review.id)
    ).toEqual([2, 1, 3]);
  });
});

describe("countActiveReviewFilters", () => {
  it("counts only the selected filters", () => {
    expect(countActiveReviewFilters({})).toBe(0);
    expect(
      countActiveReviewFilters({ categoryId: 1, year: "2024", rating: 5 })
    ).toBe(3);
  });
});
