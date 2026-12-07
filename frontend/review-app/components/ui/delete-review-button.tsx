import { deleteReviewAction } from "@/app/actions";
import ConfirmSubmitButton from "./confirm-submit-button";

/**
 * Deleting a review always asks first. The confirmation is the app's own
 * dialog, not the browser's `window.confirm`.
 */
export default function DeleteReviewButton({
  reviewId,
  itemId,
}: {
  reviewId: number;
  itemId: number;
}) {
  return (
    <form action={deleteReviewAction}>
      <input type="hidden" name="reviewId" value={reviewId} />
      <input type="hidden" name="itemId" value={itemId} />
      <ConfirmSubmitButton
        confirmation="Delete this review? This cannot be undone."
        confirmationTitle="Delete review?"
        className="text-sm font-semibold text-tomato underline-offset-4 hover:underline"
        pendingLabel="Deleting…"
      >
        Delete
      </ConfirmSubmitButton>
    </form>
  );
}
