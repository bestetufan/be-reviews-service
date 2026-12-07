"use client";

import {
  useEffect,
  useId,
  useRef,
  useState,
  type KeyboardEvent,
} from "react";

import { searchItemOptionsAction } from "@/app/actions";
import {
  ITEM_PICKER_DEBOUNCE_MS,
  ITEM_PICKER_MIN_TERM,
} from "@/lib/item-picker";
import type { ItemOptionModel } from "@/types/models";

type SearchStatus = "idle" | "loading" | "done" | "error";

/**
 * The administrator's item chooser. It loads nothing on mount: a term of at
 * least two characters is searched after the typing pauses, so the page never
 * carries the whole catalogue. A choice hands back the id (with its label), and
 * a response that arrives after a newer one is dropped instead of overwriting
 * the list the user is already looking at.
 */
export default function ItemPicker({
  id,
  selected,
  onSelect,
  onClear,
  disabled = false,
}: {
  id: string;
  selected: ItemOptionModel | null;
  onSelect: (option: ItemOptionModel) => void;
  onClear: () => void;
  disabled?: boolean;
}) {
  const listboxId = `${useId()}-listbox`;
  const [query, setQuery] = useState("");
  const [open, setOpen] = useState(false);
  const [highlighted, setHighlighted] = useState(0);
  const [options, setOptions] = useState<ItemOptionModel[]>([]);
  const [status, setStatus] = useState<SearchStatus>("idle");
  const [message, setMessage] = useState<string>();
  // The term the user is typing again after a failed request. Bumping it runs
  // the same search without asking the user to retype anything.
  const [attempt, setAttempt] = useState(0);
  // Every term owns a ticket. A response whose ticket is no longer the current
  // one belongs to a term the user has already moved past.
  const ticket = useRef(0);

  const term = query.trim();
  const canSearch = term.length >= ITEM_PICKER_MIN_TERM;

  useEffect(() => {
    if (!canSearch) {
      return;
    }

    // A newer term invalidates whatever was in flight for the previous one.
    const current = ++ticket.current;

    const timer = setTimeout(async () => {
      setStatus("loading");
      setMessage(undefined);

      const result = await searchItemOptionsAction(term);

      if (current !== ticket.current) {
        return;
      }

      if (result.status === "error") {
        setStatus("error");
        setOptions([]);
        setMessage(result.message);
        return;
      }

      setStatus("done");
      setOptions(result.options);
      setHighlighted(0);
    }, ITEM_PICKER_DEBOUNCE_MS);

    return () => clearTimeout(timer);
  }, [term, canSearch, attempt]);

  function reset() {
    ticket.current++;
    setQuery("");
    setOptions([]);
    setStatus("idle");
    setMessage(undefined);
    setOpen(false);
    setHighlighted(0);
  }

  function pick(option: ItemOptionModel) {
    reset();
    onSelect(option);
  }

  function clear() {
    reset();
    onClear();
  }

  function handleKeyDown(event: KeyboardEvent<HTMLInputElement>) {
    if (event.key === "ArrowDown") {
      event.preventDefault();
      setOpen(true);
      setHighlighted(
        options.length === 0
          ? 0
          : Math.min(highlighted + 1, options.length - 1)
      );
      return;
    }

    if (event.key === "ArrowUp") {
      event.preventDefault();
      setOpen(true);
      setHighlighted(Math.max(highlighted - 1, 0));
      return;
    }

    if (event.key === "Enter") {
      event.preventDefault();

      if (open && options[highlighted]) {
        pick(options[highlighted]);
      }
      return;
    }

    if (event.key === "Escape") {
      setOpen(false);
    }
  }

  return (
    <div
      className="relative"
      onBlur={(event) => {
        if (!event.currentTarget.contains(event.relatedTarget as Node | null)) {
          setOpen(false);
        }
      }}
    >
      {selected ? (
        <div className="mb-2 flex items-center justify-between gap-2 rounded-lg border border-edge bg-paper-2 px-3 py-2 text-sm text-ink dark:border-edge-dark dark:bg-night dark:text-paper">
          <span className="min-w-0 truncate">
            <span className="font-semibold">{selected.name}</span>
            <span className="text-ink-2 dark:text-paper/60">
              {" "}
              — {selected.categoryName}
            </span>
          </span>
          <button
            type="button"
            aria-label={`Clear ${selected.name}`}
            onClick={clear}
            className="rounded-full px-1 text-ink-2 hover:text-tomato dark:text-paper/60 dark:hover:text-tomato"
          >
            ×
          </button>
        </div>
      ) : null}

      <input
        id={id}
        type="text"
        role="combobox"
        aria-expanded={open}
        aria-controls={listboxId}
        aria-autocomplete="list"
        aria-activedescendant={
          open && options[highlighted]
            ? `${listboxId}-${highlighted}`
            : undefined
        }
        autoComplete="off"
        value={query}
        disabled={disabled}
        placeholder={
          selected ? "Search to change the item" : "Search items by title"
        }
        onChange={(event) => {
          const value = event.target.value;

          setQuery(value);
          setOpen(true);

          // A term below the minimum cannot be searched. Clearing here, in the
          // handler, drops the list and any request still in flight for the
          // longer term the user just shortened.
          if (value.trim().length < ITEM_PICKER_MIN_TERM) {
            ticket.current++;
            setStatus("idle");
            setOptions([]);
            setMessage(undefined);
            setHighlighted(0);
          }
        }}
        onFocus={() => setOpen(true)}
        onKeyDown={handleKeyDown}
        className="input"
      />

      {open ? (
        <div className="popover absolute z-20 mt-2 w-full overflow-hidden">
          {!canSearch ? (
            <p className="px-3 py-2 text-sm text-ink-2 dark:text-paper/60">
              Type at least {ITEM_PICKER_MIN_TERM} characters to search.
            </p>
          ) : null}

          {canSearch && status === "loading" ? (
            <p
              role="status"
              className="px-3 py-2 text-sm text-ink-2 dark:text-paper/70"
            >
              Searching…
            </p>
          ) : null}

          {canSearch && status === "error" ? (
            <div role="alert" className="px-3 py-2">
              <p className="text-sm font-semibold text-tomato">{message}</p>
              <button
                type="button"
                onClick={() => setAttempt((value) => value + 1)}
                className="mt-1 text-xs font-semibold text-ink-2 underline hover:text-tomato dark:text-paper/60"
              >
                Try again
              </button>
            </div>
          ) : null}

          {canSearch && status === "done" && options.length === 0 ? (
            <p className="px-3 py-2 text-sm text-ink-2 dark:text-paper/60">
              No items match “{term}”.
            </p>
          ) : null}

          {options.length > 0 ? (
            <ul id={listboxId} role="listbox" className="max-h-60 overflow-auto py-1">
              {options.map((option, index) => (
                <li
                  key={option.id}
                  id={`${listboxId}-${index}`}
                  role="option"
                  aria-selected={index === highlighted}
                  onMouseEnter={() => setHighlighted(index)}
                  onMouseDown={(event) => event.preventDefault()}
                  onClick={() => pick(option)}
                  className={`flex cursor-pointer items-center justify-between gap-2 px-3 py-2 text-sm ${
                    index === highlighted
                      ? "bg-paper-2 text-ink dark:bg-night-2 dark:text-paper"
                      : "text-ink-2 hover:bg-paper-2 dark:text-paper/70 dark:hover:bg-night-2"
                  }`}
                >
                  <span className="min-w-0 truncate">
                    {option.name}
                    <span className="text-ink-2 dark:text-paper/60">
                      {" "}
                      — {option.categoryName}
                    </span>
                  </span>
                </li>
              ))}
            </ul>
          ) : null}
        </div>
      ) : null}
    </div>
  );
}
