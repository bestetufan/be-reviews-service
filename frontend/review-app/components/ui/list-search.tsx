"use client";

import { useRouter } from "next/navigation";
import {
  useCallback,
  useEffect,
  useRef,
  useState,
  type FormEvent,
} from "react";

import { LIST_SEARCH_MAX_LENGTH } from "@/lib/list-search";

const COMMIT_DELAY_MS = 400;

/**
 * A live search box for a server-rendered list. Typing commits the term to the
 * query string after a short pause, so the list starts filtering without a
 * submit, while the same form still works with the keyboard or the icon.
 *
 * The current sort and filters travel as hidden fields. The URL stays the
 * source of truth: a new server render copies its `q` back into the box, and a
 * cleared box lists everything again.
 */
export default function ListSearch({
  action,
  defaultValue,
  hidden,
  label,
  placeholder,
}: {
  action: string;
  defaultValue?: string;
  hidden?: Record<string, string | undefined>;
  label: string;
  placeholder?: string;
}) {
  const router = useRouter();
  const [term, setTerm] = useState(defaultValue ?? "");
  // The term the URL already carries. While a commit is in flight the two
  // differ, and the sync below must not overwrite what the user typed.
  const committedTerm = useRef(defaultValue ?? "");
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);

  // The parent builds the hidden object on every render, so compare its
  // contents instead of its identity.
  const hiddenKey = JSON.stringify(hidden ?? {});

  const clearTimer = useCallback(() => {
    if (timer.current) {
      clearTimeout(timer.current);
      timer.current = null;
    }
  }, []);

  const hrefFor = useCallback(
    (
      nextTerm: string,
      currentHidden: Record<string, string | undefined> | undefined
    ) => {
      const params = new URLSearchParams();
      for (const [name, value] of Object.entries(currentHidden ?? {})) {
        if (value) {
          params.set(name, value);
        }
      }
      const trimmed = nextTerm.trim();
      if (trimmed) {
        params.set("q", trimmed);
      }

      const query = params.toString();
      return query ? `${action}?${query}` : action;
    },
    [action]
  );

  const commit = useCallback(
    (
      nextTerm: string,
      currentHidden: Record<string, string | undefined> | undefined
    ) => {
      committedTerm.current = nextTerm.trim();
      router.replace(hrefFor(nextTerm, currentHidden), { scroll: false });
    },
    [hrefFor, router]
  );

  // A navigation from outside owns the box again. The pending debounce belongs
  // to the previous query, so it is dropped.
  useEffect(() => {
    clearTimer();
    const next = defaultValue ?? "";
    if (next !== committedTerm.current) {
      committedTerm.current = next;
      setTerm(next);
    }
  }, [defaultValue, hiddenKey, clearTimer]);

  useEffect(() => clearTimer, [clearTimer]);

  function changeTerm(value: string) {
    setTerm(value);
    clearTimer();

    const next = value.trim();
    if (next === committedTerm.current) {
      return;
    }
    // An emptied box reloads the plain list at once instead of waiting for
    // the debounce; every other change waits for the typing to pause.
    if (next === "") {
      commit("", hidden);
      return;
    }

    timer.current = setTimeout(
      () => commit(next, hidden),
      COMMIT_DELAY_MS
    );
  }

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    clearTimer();

    const next = term.trim();
    if (next !== committedTerm.current) {
      commit(next, hidden);
    }
  }

  return (
    <form
      action={action}
      method="get"
      role="search"
      onSubmit={handleSubmit}
      className="relative w-44 sm:w-56"
    >
      {Object.entries(hidden ?? {}).map(([name, value]) =>
        value ? (
          <input key={name} type="hidden" name={name} value={value} />
        ) : null
      )}

      <input
        type="search"
        name="q"
        value={term}
        onChange={(event) => changeTerm(event.target.value)}
        maxLength={LIST_SEARCH_MAX_LENGTH}
        aria-label={label}
        placeholder={placeholder ?? label}
        className="input w-full min-w-0 py-1.5 pr-9 text-sm"
      />
      <button
        type="submit"
        aria-label={label}
        title={label}
        className="absolute top-1/2 right-1.5 grid size-7 -translate-y-1/2 place-items-center rounded-full text-ink-2 transition hover:bg-paper-2 hover:text-ink dark:text-paper/60 dark:hover:bg-night-2 dark:hover:text-paper"
      >
        <svg
          aria-hidden="true"
          viewBox="0 0 20 20"
          fill="none"
          stroke="currentColor"
          strokeWidth="2"
          className="size-4"
        >
          <circle cx="8.5" cy="8.5" r="5.5" />
          <path d="m13 13 4 4" strokeLinecap="round" />
        </svg>
      </button>
    </form>
  );
}
