import { cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import UserMenu from "./user-menu";

const mocks = vi.hoisted(() => ({
  signOut: vi.fn(),
}));

vi.mock("next-auth/react", () => ({
  signOut: mocks.signOut,
}));

afterEach(cleanup);

beforeEach(() => {
  mocks.signOut.mockReset();
});

describe("UserMenu", () => {
  it("keeps Preferences and Sign out behind the username menu", () => {
    const { getByRole, queryByRole } = render(<UserMenu username="demo" />);

    expect(queryByRole("menuitem", { name: "Preferences" })).toBeNull();

    fireEvent.click(getByRole("button", { name: "Account menu for demo" }));

    expect(
      getByRole("menuitem", { name: "Preferences" }).getAttribute("href")
    ).toBe("/preferences");

    fireEvent.click(getByRole("menuitem", { name: "Sign out" }));

    expect(mocks.signOut).toHaveBeenCalledWith({ callbackUrl: "/" });
  });
});
