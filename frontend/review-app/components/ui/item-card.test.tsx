import { cleanup, render } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import ItemCard from "./item-card";
import type { ItemModel } from "@/types/models";

vi.mock("@/app/actions", () => ({
  toggleWatchlistAction: async () => undefined,
}));

afterEach(cleanup);

const item: ItemModel = {
  id: 2,
  name: "Dune",
  genres: [],
  releaseDate: "2021-10-22T00:00:00Z",
  categoryId: 1,
  categoryName: "Movies",
};

describe("ItemCard watchlist control", () => {
  it("hides the watchlist action from signed-out visitors", () => {
    const { queryByRole, queryByText } = render(
      <ItemCard item={item} searchQuery="" signedIn={false} watched={false} />
    );

    expect(queryByText("Save for later")).toBeNull();
    expect(queryByRole("button")).toBeNull();
  });

  it("offers the watchlist action to signed-in visitors", () => {
    const { getByRole } = render(
      <ItemCard item={item} searchQuery="" signedIn watched={false} />
    );

    expect(getByRole("button", { name: "Save for later" })).toBeTruthy();
  });

  it("shows the watched state to a signed-in visitor", () => {
    const { getByRole } = render(
      <ItemCard item={item} searchQuery="" signedIn watched />
    );

    expect(getByRole("button", { name: "On your watchlist ✓" })).toBeTruthy();
  });
});
