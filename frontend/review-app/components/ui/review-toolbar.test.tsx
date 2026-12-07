import { cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import ReviewToolbar from "./review-toolbar";

vi.mock("next/navigation", () => ({
  useRouter: () => ({ replace: vi.fn() }),
}));

afterEach(cleanup);

const OPTIONS = {
  categories: [{ id: 1, name: "Movies" }],
  years: ["2024"],
  ratings: [5],
};

describe("ReviewToolbar", () => {
  it("renders sort, filter and search as separate controls", () => {
    const { getByLabelText, getByRole, getByText } = render(
      <ReviewToolbar
        sort="review-newest"
        filters={{}}
        options={OPTIONS}
        activeFilterCount={0}
      />
    );

    expect(getByText("Sort: Newest review")).toBeTruthy();
    expect(getByText("Filter")).toBeTruthy();
    expect(getByLabelText("Category")).toBeTruthy();
    expect(getByLabelText("Review year")).toBeTruthy();
    expect(getByLabelText("Rating")).toBeTruthy();
    expect(
      getByRole("searchbox", { name: "Search your reviews" })
    ).toBeTruthy();
  });

  it("carries the search into the sort links and the filter form", () => {
    const { container, getByRole } = render(
      <ReviewToolbar
        sort="review-newest"
        filters={{ search: "dune" }}
        options={OPTIONS}
        activeFilterCount={0}
      />
    );

    expect(
      getByRole("link", { name: "Oldest review" }).getAttribute("href")
    ).toBe("/reviews?sort=review-oldest&q=dune");
    expect(
      container.querySelector('input[type="hidden"][name="q"]')?.getAttribute(
        "value"
      )
    ).toBe("dune");
  });

  it("keeps the active filters when the sort changes", () => {
    const { getByRole } = render(
      <ReviewToolbar
        sort="review-newest"
        filters={{ categoryId: 1, year: "2024", rating: 5 }}
        options={OPTIONS}
        activeFilterCount={3}
      />
    );

    expect(
      getByRole("link", { name: "Oldest review" }).getAttribute("href")
    ).toBe("/reviews?sort=review-oldest&categoryId=1&year=2024&rating=5");
    expect(
      getByRole("link", { name: "Newest release" }).getAttribute("href")
    ).toBe("/reviews?sort=release-newest&categoryId=1&year=2024&rating=5");
    expect(
      getByRole("link", { name: "Oldest release" }).getAttribute("href")
    ).toBe("/reviews?sort=release-oldest&categoryId=1&year=2024&rating=5");
  });

  it("closes the sort panel after choosing an option", () => {
    const { container, getByRole } = render(
      <ReviewToolbar
        sort="review-newest"
        filters={{}}
        options={OPTIONS}
        activeFilterCount={0}
      />
    );
    const sortPanel = container.querySelector("details");
    expect(sortPanel).not.toBeNull();
    if (!sortPanel) {
      return;
    }

    sortPanel.open = true;
    const preventNavigation = (event: MouseEvent) => event.preventDefault();
    document.addEventListener("click", preventNavigation, { capture: true });
    try {
      fireEvent.click(getByRole("link", { name: "Oldest review" }));
    } finally {
      document.removeEventListener("click", preventNavigation, {
        capture: true,
      });
    }

    expect(sortPanel.open).toBe(false);
  });

  it("closes the open panels when a pointer lands outside", () => {
    const { container } = render(
      <ReviewToolbar
        sort="review-newest"
        filters={{}}
        options={OPTIONS}
        activeFilterCount={0}
      />
    );
    const panels = Array.from(container.querySelectorAll("details"));
    expect(panels).toHaveLength(2);
    panels.forEach((panel) => {
      panel.open = true;
    });

    fireEvent.pointerDown(document.body);

    panels.forEach((panel) => expect(panel.open).toBe(false));
  });
});
