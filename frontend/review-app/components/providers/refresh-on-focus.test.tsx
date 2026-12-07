import { cleanup, render } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

const mocks = vi.hoisted(() => ({ refresh: vi.fn() }));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ refresh: mocks.refresh }),
}));

import RefreshOnFocus from "./refresh-on-focus";

let visibility: DocumentVisibilityState;

beforeEach(() => {
  mocks.refresh.mockReset();
  visibility = "visible";
  Object.defineProperty(document, "visibilityState", {
    configurable: true,
    get: () => visibility,
  });
  vi.useFakeTimers();
});

afterEach(() => {
  cleanup();
  vi.useRealTimers();
  delete (document as unknown as Record<string, unknown>).visibilityState;
});

describe("RefreshOnFocus", () => {
  it("refreshes the page when the tab becomes visible", () => {
    render(<RefreshOnFocus />);

    document.dispatchEvent(new Event("visibilitychange"));

    expect(mocks.refresh).toHaveBeenCalledTimes(1);
  });

  it("ignores the event while the tab stays hidden", () => {
    render(<RefreshOnFocus />);
    visibility = "hidden";

    document.dispatchEvent(new Event("visibilitychange"));

    expect(mocks.refresh).not.toHaveBeenCalled();
  });

  it("refreshes on window focus without repeating a duplicate event", () => {
    render(<RefreshOnFocus />);

    window.dispatchEvent(new Event("focus"));
    window.dispatchEvent(new Event("focus"));

    expect(mocks.refresh).toHaveBeenCalledTimes(1);

    vi.advanceTimersByTime(1000);
    window.dispatchEvent(new Event("focus"));

    expect(mocks.refresh).toHaveBeenCalledTimes(2);
  });

  it("stops listening after unmount", () => {
    const { unmount } = render(<RefreshOnFocus />);

    unmount();
    document.dispatchEvent(new Event("visibilitychange"));
    window.dispatchEvent(new Event("focus"));

    expect(mocks.refresh).not.toHaveBeenCalled();
  });
});
