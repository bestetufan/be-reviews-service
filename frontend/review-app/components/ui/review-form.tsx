"use client";

import { useActionState, useEffect, useRef, useState } from "react";

import { createReviewAction, updateReviewAction } from "@/app/actions";
import { idleFormState } from "@/lib/form-state";
import type { ReviewModel } from "@/types/models";
import SubmitButton from "./submit-button";

const LIMITS = {
  title: 50,
  review: 500,
};

function StarPicker({ defaultValue }: { defaultValue: number }) {
  const [score, setScore] = useState(defaultValue);
  const [hovered, setHovered] = useState(0);
  const shown = hovered || score;

  return (
    <div className="flex items-center gap-1">
      <input type="hidden" name="rating" value={score} />
      {[1, 2, 3, 4, 5].map((value) => (
        <button
          key={value}
          type="button"
          aria-label={`${value} out of 5`}
          aria-pressed={value === score}
          onMouseEnter={() => setHovered(value)}
          onMouseLeave={() => setHovered(0)}
          onFocus={() => setHovered(value)}
          onBlur={() => setHovered(0)}
          onClick={() => setScore(value)}
          className="rounded p-0.5 transition-transform hover:scale-110 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-tomato"
        >
          <svg
            viewBox="0 0 24 24"
            className={`size-7 stroke-[1.5] ${
              value <= shown
                ? "fill-honey text-honey"
                : "fill-transparent text-ink-2/40 dark:text-paper/30"
            }`}
            stroke="currentColor"
            strokeLinejoin="round"
            aria-hidden="true"
          >
            <path d="M12 3.6l2.5 5.2 5.7.8-4.1 4 1 5.7-5.1-2.7-5.1 2.7 1-5.7-4.1-4 5.7-.8z" />
          </svg>
        </button>
      ))}
    </div>
  );
}

export default function ReviewForm({
  itemId,
  review,
  onSaved,
}: {
  itemId: number;
  review?: ReviewModel;
  /** Called once the server action reports success, e.g. to close an editor. */
  onSaved?: () => void;
}) {
  const editing = Boolean(review);
  const action = editing ? updateReviewAction : createReviewAction;
  const [state, formAction] = useActionState(action, idleFormState);

  // Kept in a ref so an inline callback from the parent does not re-run the
  // effect on every render.
  const onSavedRef = useRef(onSaved);

  useEffect(() => {
    onSavedRef.current = onSaved;
  }, [onSaved]);

  useEffect(() => {
    if (state.status === "success") {
      onSavedRef.current?.();
    }
  }, [state]);

  return (
    <form
      key={state.status === "success" ? "sent" : "draft"}
      action={formAction}
      className="w-full min-w-0 space-y-4"
    >
      <input type="hidden" name="itemId" value={itemId} />
      {review ? <input type="hidden" name="reviewId" value={review.id} /> : null}

      <div>
        <label htmlFor={`title-${itemId}`} className="label">
          Title
        </label>
        <input
          id={`title-${itemId}`}
          name="title"
          required
          maxLength={LIMITS.title}
          defaultValue={review?.title ?? ""}
          placeholder="One line that sums it up"
          className="input"
        />
      </div>

      <div>
        <span className="label">Rating</span>
        <StarPicker defaultValue={review?.rating ?? 5} />
      </div>

      <div>
        <label htmlFor={`review-${itemId}`} className="label">
          Review
        </label>
        <textarea
          id={`review-${itemId}`}
          name="review"
          rows={5}
          maxLength={LIMITS.review}
          defaultValue={review?.review ?? ""}
          placeholder="What should someone know before they try it?"
          className="input resize-y"
        />
      </div>

      {state.status === "error" ? (
        <p role="alert" className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20">
          {state.message}
        </p>
      ) : null}
      {state.status === "success" ? (
        <p role="status" className="rounded-2xl bg-teal-2 px-3 py-2 text-sm font-semibold text-teal dark:bg-teal/20 dark:text-teal-lite">
          {state.message}
        </p>
      ) : null}

      <SubmitButton
        className="btn btn-primary w-full sm:w-auto sm:min-w-44"
        pendingLabel={editing ? "Saving…" : "Publishing…"}
      >
        {editing ? "Save changes" : "Publish review"}
      </SubmitButton>
    </form>
  );
}
