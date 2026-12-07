"use client";

import { useId, useMemo, useState, type KeyboardEvent } from "react";

import type { GenreModel } from "@/types/models";

const MAX_GENRES = 10;
const MAX_LENGTH = 30;

/** Characters that mean "more than one genre"; the API refuses them too. */
const SEPARATORS = /[,;|\r\n]/;

function fold(value: string): string {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase();
}

function validationError(name: string, selected: string[]): string | null {
  const value = name.trim();

  if (!value) {
    return "Type a genre name.";
  }
  if (SEPARATORS.test(value)) {
    return "Add one genre at a time; commas, semicolons and line breaks are not allowed.";
  }
  if (value.length > MAX_LENGTH) {
    return `Genres are limited to ${MAX_LENGTH} characters.`;
  }
  if (selected.length >= MAX_GENRES) {
    return `An item can have at most ${MAX_GENRES} genres.`;
  }
  if (selected.some((genre) => fold(genre) === fold(value))) {
    return `“${value}” is already selected.`;
  }

  return null;
}

/**
 * A searchable multi-select for the shared genre catalogue. Selected genres
 * are chips and are submitted as one hidden `genres` entry each, so the server
 * never has to guess where one name ends and the next begins. A name that is
 * not in the catalogue yet can be typed in and is created on save.
 */
export default function GenrePicker({
  id,
  options,
  value,
  onChange,
  disabled = false,
}: {
  id: string;
  options: GenreModel[];
  value: string[];
  onChange: (genres: string[]) => void;
  disabled?: boolean;
}) {
  const listboxId = `${useId()}-listbox`;
  const [query, setQuery] = useState("");
  const [open, setOpen] = useState(false);
  const [highlighted, setHighlighted] = useState(0);
  const [error, setError] = useState<string | null>(null);

  const selectedKeys = useMemo(
    () => new Set(value.map((genre) => fold(genre))),
    [value]
  );
  const foldedQuery = fold(query.trim());

  const filtered = useMemo(
    () =>
      options
        .filter((option) => !selectedKeys.has(fold(option.name)))
        .filter(
          (option) => !foldedQuery || fold(option.name).includes(foldedQuery)
        )
        .slice(0, 8),
    [options, selectedKeys, foldedQuery]
  );

  const newName = query.trim();
  const matchesExisting = options.some(
    (option) => fold(option.name) === fold(newName)
  );
  const newGenreError = newName
    ? validationError(newName, value)
    : null;
  const addCandidate =
    newName && !matchesExisting && !newGenreError ? newName : null;

  const liveError =
    newName &&
    (SEPARATORS.test(newName) || newName.length > MAX_LENGTH)
      ? validationError(newName, value)
      : null;

  const choices = [
    ...filtered.map((option) => ({ kind: "existing" as const, name: option.name })),
    ...(addCandidate
      ? [{ kind: "new" as const, name: addCandidate }]
      : []),
  ];
  const activeIndex =
    choices.length === 0 ? 0 : Math.min(highlighted, choices.length - 1);

  function addGenre(name: string) {
    const message = validationError(name, value);

    if (message) {
      setError(message);
      return;
    }

    onChange([...value, name.trim()]);
    setQuery("");
    setOpen(false);
    setError(null);
    setHighlighted(0);
  }

  function removeGenre(genre: string) {
    onChange(value.filter((entry) => entry !== genre));
    setError(null);
    setHighlighted(0);
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === "ArrowDown") {
      event.preventDefault();
      setOpen(true);
      setHighlighted(
        choices.length === 0 ? 0 : Math.min(activeIndex + 1, choices.length - 1)
      );
      return;
    }

    if (event.key === "ArrowUp") {
      event.preventDefault();
      setOpen(true);
      setHighlighted(Math.max(activeIndex - 1, 0));
      return;
    }

    if (event.key === "Enter") {
      event.preventDefault();

      if (open && choices[activeIndex]) {
        addGenre(choices[activeIndex].name);
        return;
      }

      if (query.trim()) {
        addGenre(query);
      }
      return;
    }

    if (event.key === "Escape") {
      setOpen(false);
      return;
    }

    if (event.key === "Backspace" && !query && value.length > 0) {
      removeGenre(value[value.length - 1]);
    }
  }

  const atLimit = value.length >= MAX_GENRES;

  return (
    <div
      className="relative"
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
          setOpen(false);
        }
      }}
    >
      <input
        id={id}
        type="text"
        role="combobox"
        aria-expanded={open}
        aria-controls={listboxId}
        aria-autocomplete="list"
        aria-activedescendant={
          open && choices[activeIndex]
            ? `${listboxId}-${activeIndex}`
            : undefined
        }
        autoComplete="off"
        value={query}
        disabled={disabled || atLimit}
        placeholder={
          atLimit ? "Remove a genre to add another" : "Search or type a genre"
        }
        onChange={(event) => {
          setQuery(event.target.value);
          setOpen(true);
          setError(null);
          setHighlighted(0);
        }}
        onFocus={() => setOpen(true)}
        onKeyDown={handleKeyDown}
        className="input"
      />

      {value.length > 0 ? (
        <ul className="mt-2 flex flex-wrap gap-2">
          {value.map((genre) => (
            <li
              key={genre}
              className="inline-flex items-center gap-1 rounded-full border border-edge bg-paper-2 px-3 py-1 text-xs font-semibold text-ink dark:border-edge-dark dark:bg-night dark:text-paper"
            >
              {genre}
              <button
                type="button"
                aria-label={`Remove ${genre}`}
                onClick={() => removeGenre(genre)}
                className="ml-0.5 rounded-full px-1 text-ink-2 hover:text-tomato dark:text-paper/60 dark:hover:text-tomato"
              >
                ×
              </button>
            </li>
          ))}
        </ul>
      ) : null}

      {open && !atLimit ? (
        <div className="popover absolute z-20 mt-2 w-full overflow-hidden">
          {choices.length > 0 ? (
            <ul id={listboxId} role="listbox" className="max-h-60 overflow-auto py-1">
              {choices.map((choice, index) => (
                <li
                  key={`${choice.kind}-${choice.name}`}
                  id={`${listboxId}-${index}`}
                  role="option"
                  aria-selected={index === activeIndex}
                  onMouseEnter={() => setHighlighted(index)}
                  onMouseDown={(event) => event.preventDefault()}
                  onClick={() => addGenre(choice.name)}
                  className={`flex cursor-pointer items-center justify-between gap-2 px-3 py-2 text-sm ${
                    index === activeIndex
                      ? "bg-paper-2 text-ink dark:bg-night-2 dark:text-paper"
                      : "text-ink-2 hover:bg-paper-2 dark:text-paper/70 dark:hover:bg-night-2"
                  }`}
                >
                  <span>{choice.name}</span>
                  {choice.kind === "new" ? (
                    <span className="text-[0.65rem] font-bold tracking-wide text-teal uppercase dark:text-teal-lite">
                      New
                    </span>
                  ) : null}
                </li>
              ))}
            </ul>
          ) : (
            <p className="px-3 py-2 text-sm text-ink-2 dark:text-paper/60">
              No genre matches. Type a new name to add it.
            </p>
          )}
        </div>
      ) : null}

      {error ?? liveError ? (
        <p role="alert" className="mt-1 text-xs font-semibold text-tomato">
          {error ?? liveError}
        </p>
      ) : (
        <p className="mt-1 text-xs text-ink-2 dark:text-paper/60">
          Pick from the catalogue or type a new genre. Up to {MAX_GENRES},{" "}
          {MAX_LENGTH} characters each.
        </p>
      )}

      {value.map((genre) => (
        <input key={genre} type="hidden" name="genres" value={genre} />
      ))}
    </div>
  );
}
