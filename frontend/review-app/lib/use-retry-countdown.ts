"use client";

import { useEffect, useState } from "react";

import type { FormState } from "@/lib/form-state";

/**
 * Whole seconds left before a rate-limited form may submit again. The API's
 * Retry-After starts the clock and the value ticks down on its own, so the
 * button returns without a reload. The state object identifies one API answer:
 * a new answer restarts the countdown even when the number is unchanged.
 */
export default function useRetryCountdown(
  state: Pick<FormState, "retryAfterSeconds"> | null
): number {
  const seconds = state?.retryAfterSeconds ?? 0;
  const [seen, setSeen] = useState(state);
  const [remaining, setRemaining] = useState(seconds);

  // Adjusting state when the caller hands over a new answer. React applies
  // this during render, so the button carries the new window immediately.
  if (seen !== state) {
    setSeen(state);
    setRemaining(seconds);
  }

  useEffect(() => {
    if (remaining <= 0) {
      return;
    }

    const timer = window.setInterval(() => {
      setRemaining((current) => (current > 0 ? current - 1 : 0));
    }, 1000);

    return () => window.clearInterval(timer);
  }, [remaining]);

  return remaining;
}
