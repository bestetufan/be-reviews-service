"use client";

import { useRouter } from "next/navigation";
import { useEffect } from "react";

// Switching tabs fires both `visibilitychange` and `focus`. The cooldown keeps
// that pair from sending two refresh requests for the same activation.
const MIN_REFRESH_INTERVAL_MS = 1000;

/**
 * Refreshes the current server-rendered page when the tab becomes active again.
 * A Server Action revalidates the tab that submitted it, so a second tab would
 * otherwise keep showing the data it received when it was loaded.
 */
export default function RefreshOnFocus() {
  const router = useRouter();

  useEffect(() => {
    let lastRefresh = 0;

    function refreshWhenVisible() {
      if (document.visibilityState !== "visible") {
        return;
      }

      const now = Date.now();
      if (now - lastRefresh < MIN_REFRESH_INTERVAL_MS) {
        return;
      }

      lastRefresh = now;
      router.refresh();
    }

    window.addEventListener("focus", refreshWhenVisible);
    document.addEventListener("visibilitychange", refreshWhenVisible);

    return () => {
      window.removeEventListener("focus", refreshWhenVisible);
      document.removeEventListener("visibilitychange", refreshWhenVisible);
    };
  }, [router]);

  return null;
}
