import { toggleWatchlistAction } from "@/app/actions";

export default function WatchlistButton({
  itemId,
  watched,
  className,
  formClassName,
}: {
  itemId: number;
  watched: boolean;
  className?: string;
  formClassName?: string;
}) {
  return (
    <form
      action={toggleWatchlistAction}
      className={formClassName ?? "h-full w-full"}
    >
      <input type="hidden" name="itemId" value={itemId} />
      <input type="hidden" name="intent" value={watched ? "remove" : "add"} />
      <button
        type="submit"
        aria-pressed={watched}
        className={`btn ${watched ? "btn-ghost" : "btn-primary"} ${className ?? ""}`}
      >
        {watched ? "On your watchlist ✓" : "Save for later"}
      </button>
    </form>
  );
}
