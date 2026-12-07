"use client";

import { usePathname, useRouter } from "next/navigation";
import { useCallback, useEffect, useRef, useState } from "react";

const COMMIT_DELAY_MS = 400;

/**
 * The People search box. The URL stays the source of truth for what the server
 * fetched: typing waits for a short pause and then replaces the `q` parameter,
 * dropping the page number so a new search starts on the first page. A
 * navigation from elsewhere (history, a page link) is copied back into the box.
 */
export default function AdminUsersSearch({ value }: { value: string }) {
  const router = useRouter();
  const pathname = usePathname();
  const [term, setTerm] = useState(value);
  const committed = useRef(value);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const clearTimer = useCallback(() => {
    if (timer.current) {
      clearTimeout(timer.current);
      timer.current = null;
    }
  }, []);

  useEffect(() => {
    clearTimer();

    if (value !== committed.current) {
      committed.current = value;
      setTerm(value);
    }
  }, [value, clearTimer]);

  useEffect(() => clearTimer, [clearTimer]);

  const navigate = useCallback(
    (nextTerm: string) => {
      committed.current = nextTerm;

      const params = new URLSearchParams();
      if (nextTerm) {
        params.set("q", nextTerm);
      }
      const query = params.toString();

      router.replace(`${pathname}${query ? `?${query}` : ""}`, {
        scroll: false,
      });
    },
    [pathname, router]
  );

  const changeTerm = (next: string) => {
    setTerm(next);
    clearTimer();

    const trimmed = next.trim();
    if (trimmed === committed.current) {
      return;
    }
    if (!trimmed) {
      navigate("");
      return;
    }

    timer.current = setTimeout(() => navigate(trimmed), COMMIT_DELAY_MS);
  };

  return (
    <form
      role="search"
      onSubmit={(event) => {
        event.preventDefault();
        clearTimer();
        navigate(term.trim());
      }}
    >
      <label htmlFor="admin-user-search" className="sr-only">
        Search people by username or e-mail
      </label>
      <input
        id="admin-user-search"
        type="search"
        placeholder="Search by username or e-mail…"
        value={term}
        onChange={(event) => changeTerm(event.target.value)}
        className="input"
      />
    </form>
  );
}
