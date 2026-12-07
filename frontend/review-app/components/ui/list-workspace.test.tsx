import { cleanup, fireEvent, render, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import ListWorkspace from "./list-workspace";
import type { UserListModel } from "@/types/models";

const mocks = vi.hoisted(() => ({
  manageListAction: vi.fn(),
}));

vi.mock("@/app/actions", () => ({
  manageListAction: mocks.manageListAction,
  deleteListAction: vi.fn(),
}));

afterEach(cleanup);

beforeEach(() => {
  mocks.manageListAction.mockReset();
  mocks.manageListAction.mockResolvedValue({
    status: "success",
    message: "List created.",
  });
});

const list: UserListModel = {
  id: 4,
  name: "Favorites",
  userId: 1,
  createdAt: "2026-01-01T00:00:00Z",
  items: [],
  itemCount: 0,
};

describe("ListWorkspace", () => {
  it("keeps the create/rename form closed until the owner asks for it", () => {
    const { queryByLabelText, getByRole } = render(
      <ListWorkspace lists={[list]} username="demo" />
    );

    expect(queryByLabelText("Name")).toBeNull();

    fireEvent.click(getByRole("button", { name: "Manage your lists" }));

    expect(getByRole("button", { name: "Create list" })).toBeTruthy();
  });

  it("closes the form again once an action succeeds", async () => {
    const { container, getByLabelText, getByRole, queryByLabelText } = render(
      <ListWorkspace lists={[list]} username="demo" />
    );

    fireEvent.click(getByRole("button", { name: "Manage your lists" }));
    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Watched in 2026" },
    });
    fireEvent.submit(container.querySelector("form")!);

    await waitFor(() => expect(queryByLabelText("Name")).toBeNull());
    expect(
      getByRole("button", { name: "Manage your lists" })
    ).toBeTruthy();
  });

  it("offers the create shortcut on an empty shelf", () => {
    const { getByRole } = render(<ListWorkspace lists={[]} username="demo" />);

    fireEvent.click(getByRole("button", { name: "Create a list" }));

    expect(getByRole("button", { name: "Create list" })).toBeTruthy();
  });
});
