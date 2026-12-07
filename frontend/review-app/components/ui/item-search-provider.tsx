"use client";

import { usePathname, useRouter } from "next/navigation";
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
} from "react";

const COMMIT_DELAY_MS = 400;

/**
 * The catalogue filters a pill can set. The search term is not part of it: the
 * provider always carries the live term into the link it builds.
 */
export type ItemSearchFilters = {
  categoryId?: number;
  genres?: readonly string[];
};

type ItemSearchContextValue = {
  /** The live value of the search box. */
  term: string;
  changeTerm: (value: string) => void;
  submitTerm: () => void;
  /** A link that keeps the live term and applies the given filters. */
  hrefFor: (filters: ItemSearchFilters) => string;
  /**
   * The category a pill is navigating to: a number for a category, null for
   * Everything, and undefined when no category navigation is in flight.
   */
  pendingCategoryId: number | null | undefined;
  /** Marks the category the user just picked so the genre row can react. */
  beginCategoryChange: (categoryId?: number) => void;
};

const ItemSearchContext = createContext<ItemSearchContextValue | null>(null);

/**
 * The search box, the category pills and the genre pills read and write one
 * live term, so a term can never linger in one of them after the other dropped
 * it. The URL stays the source of truth for what the server fetched: every
 * commit rewrites the query string, and a navigation from elsewhere (history, a
 * filter link, the pagination) is copied back into the box.
 */
export default function ItemSearchProvider({
  search,
  categoryId,
  genres,
  children,
}: {
  /** The active term of the current URL, already trimmed by the page. */
  search: string;
  categoryId?: number;
  genres?: readonly string[];
  children: React.ReactNode;
}) {
  const router = useRouter();
  const pathname = usePathname();
  const [term, setTerm] = useState(search);
  // A category pill sets this before the navigation starts, so the genre row
  // can hide the previous category's chips instead of letting them linger.
  const [pendingCategoryId, setPendingCategoryId] = useState<
    number | null | undefined
  >(undefined);
  // The term the URL already carries. While a commit is in flight the two
  // differ, and the sync below must not overwrite what the user typed.
  const committedTerm = useRef(search);
  const timer = useRef<ReturnType<typeof setTimeout> | null>(null);

  const buildHref = useCallback(
    (nextTerm: string, filters: ItemSearchFilters, hash: string) => {
      const params = new URLSearchParams();
      if (filters.categoryId) {
        params.set("categoryId", String(filters.categoryId));
      }
      for (const genre of filters.genres ?? []) {
        params.append("genre", genre);
      }
      if (nextTerm) {
        params.set("search", nextTerm);
      }
      const queryString = params.toString();

      return `${pathname}${queryString ? `?${queryString}` : ""}${hash}`;
    },
    [pathname]
  );

  const navigate = useCallback(
    (nextTerm: string) => {
      committedTerm.current = nextTerm;
      // The box lives in the hero, so a commit must not jump to the list.
      router.replace(buildHref(nextTerm, { categoryId, genres }, ""), {
        scroll: false,
      });
    },
    [buildHref, categoryId, genres, router]
  );

  const clearTimer = useCallback(() => {
    if (timer.current) {
      clearTimeout(timer.current);
      timer.current = null;
    }
  }, []);

  // A navigation from outside owns the box again. The pending debounce belongs
  // to the previous query, so it is dropped: otherwise it would fire with a
  // stale filter and undo the navigation that just happened.
  useEffect(() => {
    clearTimer();

    if (search !== committedTerm.current) {
      committedTerm.current = search;
      setTerm(search);
    }
  }, [search, clearTimer]);

  useEffect(() => clearTimer, [clearTimer]);

  // The new category is on screen once the page arrives, so the in-flight
  // marker has done its job. Adjusting it during render (instead of in an
  // effect) also clears a stale marker after a history navigation.
  const [settledCategoryId, setSettledCategoryId] = useState(categoryId);
  if (settledCategoryId !== categoryId) {
    setSettledCategoryId(categoryId);
    setPendingCategoryId(undefined);
  }

  const beginCategoryChange = useCallback(
    (nextCategoryId?: number) => {
      setPendingCategoryId(
        nextCategoryId === categoryId ? undefined : (nextCategoryId ?? null)
      );
    },
    [categoryId]
  );

  const changeTerm = useCallback(
    (value: string) => {
      setTerm(value);
      clearTimer();

      const nextTerm = value.trim();
      if (nextTerm === committedTerm.current) {
        return;
      }
      // An emptied box reloads the plain list at once instead of waiting for
      // the debounce; every other change waits for the typing to pause.
      if (nextTerm === "") {
        navigate("");
        return;
      }

      timer.current = setTimeout(() => navigate(nextTerm), COMMIT_DELAY_MS);
    },
    [clearTimer, navigate]
  );

  const submitTerm = useCallback(() => {
    clearTimer();

    const nextTerm = term.trim();
    if (nextTerm !== committedTerm.current) {
      navigate(nextTerm);
    }
  }, [clearTimer, navigate, term]);

  const hrefFor = useCallback(
    (filters: ItemSearchFilters) => buildHref(term.trim(), filters, "#browse"),
    [buildHref, term]
  );

  const value = useMemo(
    () => ({
      term,
      changeTerm,
      submitTerm,
      hrefFor,
      pendingCategoryId,
      beginCategoryChange,
    }),
    [
      term,
      changeTerm,
      submitTerm,
      hrefFor,
      pendingCategoryId,
      beginCategoryChange,
    ]
  );

  return (
    <ItemSearchContext.Provider value={value}>
      {children}
    </ItemSearchContext.Provider>
  );
}

export function useItemSearch(): ItemSearchContextValue {
  const value = useContext(ItemSearchContext);
  if (!value) {
    throw new Error("useItemSearch must be used inside ItemSearchProvider.");
  }

  return value;
}
