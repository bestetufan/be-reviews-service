import { cleanup, render } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import UserListCard from "./user-list-card";
import type { UserListModel } from "@/types/models";

vi.mock("@/app/actions", () => ({
  deleteListAction: vi.fn(),
}));

afterEach(cleanup);

function buildList(count: number): UserListModel {
  return {
    id: 4,
    name: "Favorites",
    userId: 1,
    createdAt: "2026-01-01T00:00:00Z",
    items: Array.from({ length: count }, (_, index) => ({
      id: index + 1,
      itemId: index + 1,
      createdAt: "2026-01-01T00:00:00Z",
      name: `Item ${index + 1}`,
      categoryId: 1,
      categoryName: "Movies",
      averageRating: 0,
      reviewCount: 0,
    })),
    itemCount: count,
  };
}

describe("UserListCard", () => {
  it("previews at most six posters and links the whole list", () => {
    const { container, getByRole } = render(
      <UserListCard list={buildList(9)} owner="demo" />
    );

    expect(container.querySelectorAll('[data-testid="list-poster"]').length).toBe(
      6
    );

    const listLink = getByRole("link", {
      name: "Open the Favorites list",
    });
    expect(listLink.getAttribute("href")).toBe("/demo/lists/4");
  });

  it("still shows the list without posters when it is empty", () => {
    const { getByText } = render(
      <UserListCard list={buildList(0)} owner="demo" />
    );

    expect(getByText("No items yet.")).toBeTruthy();
  });

  it("opens the personal list route and offers the owner a delete button", () => {
    const { getByRole } = render(
      <UserListCard list={buildList(1)} owner="demo" canManage />
    );

    expect(
      getByRole("link", { name: "Open the Favorites list" }).getAttribute("href")
    ).toBe("/lists/4");
    expect(getByRole("button", { name: "Delete" })).toBeTruthy();
  });

  it("hides the delete button on someone else's shelf", () => {
    const { queryByRole } = render(
      <UserListCard list={buildList(1)} owner="demo" />
    );

    expect(queryByRole("button", { name: "Delete" })).toBeNull();
  });
});
