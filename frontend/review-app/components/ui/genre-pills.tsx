"use client";

import { useRouter } from "next/navigation";
import { useId, useState, type ReactNode } from "react";

import { useItemSearch } from "@/components/ui/item-search-provider";

/** Genre chips above this count collapse behind a More chip. */
const VISIBLE_GENRE_LIMIT = 10;

const ROW = "flex min-h-7 flex-wrap items-center gap-2";

/**
 * Fades the new state of the row in without animating the whole layout. The
 * height is owned by the wrapper, so the cards never jump while it changes.
 */
function FadeIn({ children }: { children: ReactNode }) {
  return (
    <div className="animate-[genre-row-enter_200ms_ease-out] motion-reduce:animate-none">
      {children}
    </div>
  );
}

function GenreLabel() {
  return (
    <span className="text-xs font-bold tracking-[0.14em] text-ink-2 uppercase dark:text-paper/50">
      Genre
    </span>
  );
}

/**
 * The genre filter of the catalogue. The list comes from the API, so it only
 * offers genres that at least one item carries in the selected category. Until
 * a category is picked there is nothing to filter by, so the row keeps its
 * height and shows a hint instead of chips.
 *
 * A long list shows only its busiest chips (the API orders them), with the rest
 * behind a More chip. The selected chip is never one of the hidden ones.
 */
export default function GenrePills({
  genres,
  selectedGenres,
  categoryId,
}: {
  genres: string[];
  selectedGenres: readonly string[];
  categoryId?: number;
}) {
  const router = useRouter();
  const { hrefFor, pendingCategoryId } = useItemSearch();
  const [expandedCategoryId, setExpandedCategoryId] = useState<number | null>(
    null
  );
  const overflowId = useId();

  // A category pill marks the target before the page arrives. Until the new
  // list is here the previous category's chips must not be shown, otherwise
  // they would flash and then jump to a different set.
  const navigating = pendingCategoryId !== undefined;
  const targetCategoryId = navigating
    ? (pendingCategoryId ?? undefined)
    : categoryId;
  const loading = navigating && targetCategoryId !== categoryId;

  if (!targetCategoryId) {
    return (
      <div className="flex min-h-7 items-center">
        <FadeIn key="hint">
          <p className="text-xs text-ink-2/70 dark:text-paper/40">
            Pick a category to filter by genre
          </p>
        </FadeIn>
      </div>
    );
  }

  if (loading) {
    return (
      <div className="flex min-h-7 items-center">
        <FadeIn key="loading">
          <div className={ROW} aria-hidden="true">
            <GenreLabel />
            <span className="h-6 w-14 animate-pulse rounded-full bg-paper-2 motion-reduce:animate-none dark:bg-night-2" />
            <span className="h-6 w-20 animate-pulse rounded-full bg-paper-2 motion-reduce:animate-none dark:bg-night-2" />
            <span className="h-6 w-16 animate-pulse rounded-full bg-paper-2 motion-reduce:animate-none dark:bg-night-2" />
          </div>
          <span className="sr-only">Loading genres</span>
        </FadeIn>
      </div>
    );
  }

  // A category without genres has nothing to offer, but the row keeps its
  // height so the item grid does not move.
  if (genres.length === 0) {
    return <div className="min-h-7" aria-hidden="true" />;
  }

  const selected = selectedGenres.filter((genre) => genres.includes(genre));
  const isSelected = (genre: string) => selected.includes(genre);
  const overflows = genres.length > VISIBLE_GENRE_LIMIT;
  const visible = overflows
    ? genres.slice(0, VISIBLE_GENRE_LIMIT)
    : genres.slice();

  for (const genre of selected) {
    if (!visible.includes(genre)) {
      visible.push(genre);
    }
  }

  const hidden = overflows
    ? genres.filter((genre) => !visible.includes(genre))
    : [];
  const hasHiddenGenres = hidden.length > 0;
  const expanded = hasHiddenGenres && expandedCategoryId === categoryId;

  const genreChip = (genre: string) => {
    const active = isSelected(genre);
    const nextSelection = active
      ? selected.filter((selectedGenre) => selectedGenre !== genre)
      : [...selected, genre];

    return (
      <button
        type="button"
        key={genre}
        className={`chip cursor-pointer ${active ? "chip-active" : ""}`}
        aria-pressed={active}
        onClick={() =>
          router.push(hrefFor({ categoryId, genres: nextSelection }))
        }
      >
        {genre}
      </button>
    );
  };

  return (
    <div className="flex min-h-7 items-center">
      <FadeIn key={`genres-${categoryId}`}>
        <div>
          <div className={ROW}>
            <GenreLabel />
            <button
              type="button"
              className={`chip cursor-pointer ${
                selected.length === 0 ? "chip-active" : ""
              }`}
              aria-pressed={selected.length === 0}
              onClick={() => router.push(hrefFor({ categoryId }))}
            >
              All
            </button>
            {visible.map(genreChip)}
            {selected.length > 0 ? (
              <>
                <span className="text-xs text-ink-2 dark:text-paper/60">
                  {selected.length} selected
                </span>
                <button
                  type="button"
                  className="text-xs font-semibold text-ink-2 underline underline-offset-2 dark:text-paper/60"
                  onClick={() => router.push(hrefFor({ categoryId }))}
                >
                  Clear
                </button>
              </>
            ) : null}
            {hasHiddenGenres ? (
              <button
                type="button"
                className="inline-flex cursor-pointer items-center rounded-full border border-dashed border-edge bg-transparent px-3 py-1 text-[0.7rem] font-semibold tracking-wide text-ink-2/70 transition hover:border-ink/30 hover:bg-transparent hover:text-ink dark:border-edge-dark dark:bg-transparent dark:text-paper/55 dark:hover:border-paper/30 dark:hover:bg-transparent dark:hover:text-paper"
                aria-label={
                  expanded
                    ? "Show less"
                    : `Show ${hidden.length} more genres`
                }
                aria-expanded={expanded}
                aria-controls={overflowId}
                onClick={() =>
                  setExpandedCategoryId(expanded ? null : (categoryId ?? null))
                }
              >
                {expanded ? "Show less" : `+${hidden.length} more`}
              </button>
            ) : null}
          </div>
          {hasHiddenGenres ? (
            // The row grows and shrinks on its own; the grid transition keeps
            // the cards below from jumping. The collapsed panel is inert so
            // its links are neither focusable nor read by a screen reader.
            <div
              id={overflowId}
              inert={!expanded}
              aria-hidden={!expanded}
              className={`grid transition-[grid-template-rows] duration-200 ease-out motion-reduce:transition-none ${
                expanded ? "grid-rows-[1fr]" : "grid-rows-[0fr]"
              }`}
            >
              <div className="overflow-hidden">
                <div className={`${ROW} pt-2`}>{hidden.map(genreChip)}</div>
              </div>
            </div>
          ) : null}
        </div>
      </FadeIn>
    </div>
  );
}
