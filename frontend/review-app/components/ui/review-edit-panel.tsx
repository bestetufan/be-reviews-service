"use client";

import { useState, type ReactNode } from "react";
import { useRouter } from "next/navigation";

import type { ReviewModel } from "@/types/models";
import ReviewForm from "./review-form";

/**
 * The edit toggle for a review, plus the form once it is opened. The form sits
 * below the action row at the card's full width instead of being squeezed into
 * the row next to the button, and closes itself after a successful save so the
 * list shows the updated review instead of a half-finished editor.
 */
export default function ReviewEditPanel({
  review,
  actions,
}: {
  review: ReviewModel;
  actions?: ReactNode;
}) {
  const [open, setOpen] = useState(false);
  const router = useRouter();

  function handleSaved() {
    setOpen(false);
    router.refresh();
  }

  return (
    <div className="w-full min-w-0">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <button
          type="button"
          onClick={() => setOpen((value) => !value)}
          aria-expanded={open}
          aria-controls={`edit-${review.id}`}
          className="text-sm font-semibold text-teal underline-offset-4 hover:underline dark:text-teal-lite"
        >
          {open ? "Cancel" : "Edit"}
        </button>
        {actions}
      </div>

      {open ? (
        <div
          id={`edit-${review.id}`}
          className="mt-4 w-full min-w-0 rounded-2xl bg-paper-2/50 px-4 py-4 dark:bg-night/50"
        >
          <ReviewForm
            itemId={review.itemId}
            review={review}
            onSaved={handleSaved}
          />
        </div>
      ) : null}
    </div>
  );
}
