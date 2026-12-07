"use client";

import Link from "next/link";
import { useState } from "react";
import { createPortal } from "react-dom";

import { toggleListItemAction } from "@/app/actions";
import type { UserListModel } from "@/types/models";

/**
 * Opens the caller's lists and adds or removes the item. The panel is a fixed
 * overlay rendered into the body: item cards clip their contents, so an
 * absolutely positioned dropdown would be cut off by the card.
 *
 * `variant="icon"` is the compact "+" on a catalogue card; the default renders
 * the labelled button used on the item page.
 */
export default function AddToList({
  itemId,
  lists,
  variant = "button",
}: {
  itemId: number;
  lists: UserListModel[];
  variant?: "button" | "icon";
}) {
  const [open, setOpen] = useState(false);

  return (
    <>
      {variant === "icon" ? (
        <span className="group/add relative inline-flex">
          <button
            type="button"
            onClick={() => setOpen(true)}
            aria-label="Add to list"
            aria-haspopup="dialog"
            className="grid size-8 place-items-center rounded-full bg-paper/90 text-lg leading-none font-black text-ink shadow-sm transition hover:bg-tomato hover:text-white dark:bg-night/90 dark:text-paper dark:hover:bg-tomato dark:hover:text-white"
          >
            +
          </button>
          <span
            aria-hidden="true"
            className="pointer-events-none absolute top-full right-0 mt-1 rounded-md bg-ink px-2 py-1 text-xs font-semibold whitespace-nowrap text-paper opacity-0 shadow transition group-hover/add:opacity-100 dark:bg-paper dark:text-ink"
          >
            Add to list
          </span>
        </span>
      ) : (
        <button
          type="button"
          onClick={() => setOpen(true)}
          aria-haspopup="dialog"
          className="btn btn-ghost whitespace-nowrap"
        >
          Add to list
        </button>
      )}

      {open
        ? createPortal(
            <div
              role="presentation"
              onClick={() => setOpen(false)}
              className="fixed inset-0 z-50 grid place-items-center bg-ink/40 p-4"
            >
              <div
                role="dialog"
                aria-modal="true"
                aria-labelledby={`add-to-list-title-${itemId}`}
                onClick={(event) => event.stopPropagation()}
                className="card w-full max-w-sm space-y-3 p-5"
              >
                <div className="flex items-center justify-between gap-3">
                  <h2
                    id={`add-to-list-title-${itemId}`}
                    className="text-lg font-black tracking-tight"
                  >
                    Add to list
                  </h2>
                  <button
                    type="button"
                    onClick={() => setOpen(false)}
                    aria-label="Close"
                    className="grid size-8 place-items-center rounded-full text-xl font-bold text-ink-2 transition hover:bg-paper-2 dark:text-paper/70 dark:hover:bg-night-2"
                  >
                    ×
                  </button>
                </div>

                {lists.length === 0 ? (
                  <div className="space-y-3">
                    <p className="text-sm leading-6 text-ink-2 dark:text-paper/60">
                      You have no lists yet. Create one and it will show up here.
                    </p>
                    <Link
                      href="/lists"
                      className="btn btn-primary w-full"
                      onClick={() => setOpen(false)}
                    >
                      Create a list
                    </Link>
                  </div>
                ) : (
                  <div className="space-y-1">
                    {lists.map((list) => {
                      const onList = list.items.some(
                        (item) => item.itemId === itemId
                      );

                      return (
                        <form
                          key={list.id}
                          action={toggleListItemAction}
                          onSubmit={() => setOpen(false)}
                        >
                          <input type="hidden" name="listId" value={list.id} />
                          <input type="hidden" name="itemId" value={itemId} />
                          <input
                            type="hidden"
                            name="intent"
                            value={onList ? "remove" : "add"}
                          />
                          <button
                            type="submit"
                            className="w-full rounded-lg px-3 py-2 text-left text-sm font-semibold transition hover:bg-paper-2 dark:hover:bg-night-2"
                          >
                            <span aria-hidden="true" className="mr-2">
                              {onList ? "✓" : "+"}
                            </span>
                            {list.name}
                          </button>
                        </form>
                      );
                    })}

                    <Link
                      href="/lists"
                      onClick={() => setOpen(false)}
                      className="block rounded-lg px-3 py-2 text-sm font-semibold text-tomato transition hover:bg-paper-2 dark:hover:bg-night-2"
                    >
                      Manage lists
                    </Link>
                  </div>
                )}
              </div>
            </div>,
            document.body
          )
        : null}
    </>
  );
}
