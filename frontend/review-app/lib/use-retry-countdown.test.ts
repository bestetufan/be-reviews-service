import { act, renderHook } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { errorState, type FormState } from "@/lib/form-state";
import useRetryCountdown from "@/lib/use-retry-countdown";

beforeEach(() => {
  vi.useFakeTimers();
});

afterEach(() => {
  vi.useRealTimers();
});

describe("useRetryCountdown", () => {
  it("counts the API's window down to zero", () => {
    const state = errorState("Too many attempts.", 2);
    const { result } = renderHook(() => useRetryCountdown(state));

    expect(result.current).toBe(2);

    act(() => {
      vi.advanceTimersByTime(1000);
    });
    expect(result.current).toBe(1);

    act(() => {
      vi.advanceTimersByTime(1000);
    });
    expect(result.current).toBe(0);

    // The interval is cleared at zero instead of running into negatives.
    act(() => {
      vi.advanceTimersByTime(5000);
    });
    expect(result.current).toBe(0);
  });

  it("restarts when a new answer repeats the same window", () => {
    const first = errorState("Too many attempts.", 5);
    const second = errorState("Too many attempts.", 5);

    const { result, rerender } = renderHook(
      ({ state }: { state: FormState }) => useRetryCountdown(state),
      { initialProps: { state: first } }
    );

    act(() => {
      vi.advanceTimersByTime(3000);
    });
    expect(result.current).toBe(2);

    rerender({ state: second });
    expect(result.current).toBe(5);
  });
});
