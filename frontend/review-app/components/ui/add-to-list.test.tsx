import { cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import AddToList from "./add-to-list";
import type { UserListModel } from "@/types/models";

vi.mock("@/app/actions", () => ({
  toggleListItemAction: async () => undefined,
}));

afterEach(cleanup);

const list: UserListModel = {
  id: 4,
  name: "Favorites",
  userId: 1,
  createdAt: "2026-01-01T00:00:00Z",
  items: [],
  itemCount: 0,
};

describe("AddToList", () => {
  it("renders the compact + control and reveals the picker on click", () => {
    const { getByRole, getByText, queryByRole } = render(
      <AddToList itemId={2} lists={[list]} variant="icon" />
    );

    expect(queryByRole("dialog")).toBeNull();

    fireEvent.click(getByRole("button", { name: "Add to list" }));

    expect(getByRole("dialog")).toBeTruthy();
    expect(getByText("Favorites")).toBeTruthy();
  });

  it("offers a create link when the user has no lists yet", () => {
    const { getByRole, getByText } = render(
      <AddToList itemId={2} lists={[]} variant="icon" />
    );

    fireEvent.click(getByRole("button", { name: "Add to list" }));

    expect(getByText("Create a list").closest("a")?.getAttribute("href")).toBe(
      "/lists"
    );
  });

  it("marks an item already on a list so the same form removes it", () => {
    const { getByRole, getByText, container } = render(
      <AddToList
        itemId={2}
        lists={[{ ...list, itemCount: 1, items: [{ itemId: 2 } as never] }]}
      />
    );

    fireEvent.click(getByRole("button", { name: "Add to list" }));

    expect(getByText("Favorites")).toBeTruthy();
    expect(container.ownerDocument.querySelector('input[value="remove"]')).toBeTruthy();
  });
});
