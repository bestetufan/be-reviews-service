import { act, cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import AdminUsersSearch from "./admin-users-search";

const mocks = vi.hoisted(() => ({ replace: vi.fn() }));

vi.mock("next/navigation", () => ({
  usePathname: () => "/admin/users",
  useRouter: () => ({ replace: mocks.replace }),
}));

afterEach(() => {
  cleanup();
  vi.useRealTimers();
});

beforeEach(() => {
  mocks.replace.mockReset();
  vi.useFakeTimers();
});

describe("AdminUsersSearch", () => {
  it("debounces typing into the q parameter", () => {
    const { getByRole } = render(<AdminUsersSearch value="" />);

    fireEvent.change(getByRole("searchbox"), {
      target: { value: "alice" },
    });
    expect(mocks.replace).not.toHaveBeenCalled();

    act(() => vi.advanceTimersByTime(400));

    expect(mocks.replace).toHaveBeenCalledWith("/admin/users?q=alice", {
      scroll: false,
    });
  });

  it("clears the query as soon as the box is emptied", () => {
    const { getByRole } = render(<AdminUsersSearch value="alice" />);

    fireEvent.change(getByRole("searchbox"), {
      target: { value: "" },
    });

    expect(mocks.replace).toHaveBeenCalledWith("/admin/users", {
      scroll: false,
    });
  });
});
