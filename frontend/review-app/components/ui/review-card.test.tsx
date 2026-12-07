import { cleanup, render } from "@testing-library/react";
import { afterEach, describe, expect, it } from "vitest";

import ReviewCard from "./review-card";

afterEach(cleanup);

const review = {
  id: 1,
  title: "Great",
  review: "Still great.",
  rating: 5,
  createdAt: "2026-01-01T00:00:00Z",
  userId: 7,
  username: "demo",
  userImageUrl: null,
  itemId: 3,
};

describe("ReviewCard", () => {
  it("links the author to their public profile", () => {
    const { getByRole } = render(<ReviewCard review={review} />);

    const link = getByRole("link", { name: "demo" });

    expect(link.getAttribute("href")).toBe("/demo");
  });

  it("still renders the fallback label without a username", () => {
    const { getByText } = render(
      <ReviewCard review={{ ...review, username: null }} />
    );

    expect(getByText("Reviewer")).toBeTruthy();
  });

  it("does not link the author of a deleted account", () => {
    const { getByText, queryByRole } = render(
      <ReviewCard
        review={{
          ...review,
          username: "Deleted user",
          isDeleted: true,
        }}
      />
    );

    expect(getByText("Deleted user")).toBeTruthy();
    expect(queryByRole("link", { name: "Deleted user" })).toBeNull();
  });

  it("shows the reviewed item with a poster when an item is given", () => {
    const { getByRole, getByText } = render(
      <ReviewCard
        review={review}
        item={{
          id: 3,
          name: "Arrival",
          imageUrl: null,
          genres: [],
          categoryId: 1,
          categoryName: "Movies",
        }}
      />
    );

    expect(getByText("Arrival")).toBeTruthy();
    expect(getByText(/^Reviewed /)).toBeTruthy();

    const itemLinks = getByRole("link", { name: "Arrival" });
    expect(itemLinks.getAttribute("href")).toBe("/items/3");
  });
});
