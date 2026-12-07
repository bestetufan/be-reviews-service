"use client";

import { useSyncExternalStore } from "react";
import { useTheme } from "next-themes";

// The server cannot know the stored theme, so the button renders its light
// variant until the client takes over.
const subscribe = () => () => {};
const getSnapshot = () => true;
const getServerSnapshot = () => false;

export default function ThemeSwitch() {
  const { resolvedTheme, setTheme } = useTheme();
  const mounted = useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);

  const isDark = mounted && resolvedTheme === "dark";

  return (
    <button
      type="button"
      onClick={() => setTheme(isDark ? "light" : "dark")}
      aria-label={isDark ? "Switch to the light theme" : "Switch to the dark theme"}
      title={isDark ? "Switch to the light theme" : "Switch to the dark theme"}
      className="grid size-9 shrink-0 place-items-center rounded-full border border-edge bg-white/70 text-ink transition hover:bg-paper-2 dark:border-edge-dark dark:bg-night-2 dark:text-paper dark:hover:bg-night"
    >
      {isDark ? (
        <svg
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
          strokeLinecap="round"
          className="size-4"
          aria-hidden="true"
        >
          <circle cx="12" cy="12" r="4" />
          <path d="M12 2v2m0 16v2M2 12h2m16 0h2M4.9 4.9l1.4 1.4m11.4 11.4 1.4 1.4m0-14.2-1.4 1.4M6.3 17.7l-1.4 1.4" />
        </svg>
      ) : (
        <svg
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
          strokeLinecap="round"
          className="size-4"
          aria-hidden="true"
        >
          <path d="M12 3a7.5 7.5 0 0 0 7.9 12.4A9 9 0 1 1 12 3Z" />
        </svg>
      )}
    </button>
  );
}
