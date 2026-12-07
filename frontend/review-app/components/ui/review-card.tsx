import Link from "next/link";

import { formatDate } from "@/lib/format";
import { profilePath } from "@/lib/profile-path";
import ItemPoster from "./item-poster";
import Rating from "./rating";
import UserAvatar from "./user-avatar";
import type { ItemModel, ReviewModel } from "@/types/models";

export default function ReviewCard({
  review,
  mine = false,
  item,
  showAuthor = true,
  itemLink = true,
}: {
  review: ReviewModel;
  mine?: boolean;
  /**
   * When given, the card also shows which item the review is about, with its
   * poster and a link to the item page. Pass null when the item could not be
   * loaded; the fallback name still identifies the review's target.
   */
  item?: ItemModel | null;
  showAuthor?: boolean;
  itemLink?: boolean;
}) {
  const deletedAuthor = review.isDeleted === true;
  const authorName = deletedAuthor
    ? "Deleted user"
    : (review.username ?? "Reviewer");
  const author = (
    <>
      <UserAvatar
        imageUrl={deletedAuthor ? null : review.userImageUrl}
        username={deletedAuthor ? authorName : review.username}
        size="card"
      />
      <span className="truncate text-sm font-bold">{authorName}</span>
    </>
  );
  const rating = (
    <div className="flex shrink-0 items-center gap-2">
      <Rating value={review.rating} />
      <span className="text-sm font-bold text-ink-2 dark:text-paper/60">
        {review.rating}/5
      </span>
    </div>
  );
  const body = (
    <>
      <h3 className="mt-3 text-lg leading-snug font-bold tracking-tight">
        {review.title}
      </h3>

      {review.review ? (
        <p className="mt-2 text-sm leading-6 text-ink-2 dark:text-paper/70">
          {review.review}
        </p>
      ) : null}

      {mine ? (
        <div className="mt-3 flex justify-end">
          <span className="rounded-full bg-honey-2 px-2.5 py-0.5 text-[0.7rem] font-bold tracking-wide uppercase text-ink dark:bg-honey dark:text-ink">
            Yours
          </span>
        </div>
      ) : null}
    </>
  );

  if (item !== undefined) {
    const itemName = item?.name ?? `Item #${review.itemId}`;
    const poster = (
      <ItemPoster
        item={{
          id: review.itemId,
          name: itemName,
          imageUrl: item?.imageUrl ?? null,
        }}
        size="poster"
      />
    );

    return (
      <article className="card px-5 py-5">
        <div className="flex gap-4">
          <div className="w-20 shrink-0 sm:w-24">
            {itemLink ? (
              <Link
                href={`/items/${review.itemId}`}
                title={`Open ${itemName}`}
                className="relative block aspect-[2/3] overflow-hidden rounded-xl"
              >
                {poster}
              </Link>
            ) : (
              <div className="relative aspect-[2/3] overflow-hidden rounded-xl">
                {poster}
              </div>
            )}
          </div>

          <div className="min-w-0 flex-1">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <div className="flex flex-wrap items-center gap-2">
                {itemLink ? (
                  <Link
                    href={`/items/${review.itemId}`}
                    className="chip"
                    title="Open the item"
                  >
                    {itemName}
                  </Link>
                ) : (
                  <span className="chip">{itemName}</span>
                )}
                <span className="text-xs font-semibold text-ink-2 dark:text-paper/60">
                  Reviewed {formatDate(review.createdAt)}
                </span>
              </div>
              {rating}
            </div>

            {showAuthor ? (
              review.username && !deletedAuthor ? (
                <Link
                  href={profilePath(review.username)}
                  title={`View ${authorName}'s profile`}
                  className="mt-3 flex min-w-0 items-center gap-3 rounded-full transition hover:text-tomato"
                >
                  {author}
                </Link>
              ) : (
                <span
                  className={`mt-3 flex min-w-0 items-center gap-3${
                    deletedAuthor
                      ? " text-ink-2/60 dark:text-paper/40"
                      : ""
                  }`}
                >
                  {author}
                </span>
              )
            ) : null}

            {body}
          </div>
        </div>
      </article>
    );
  }

  return (
    <article className="card px-5 py-5">
      <div className="flex items-start justify-between gap-3">
        {review.username && !deletedAuthor ? (
          <Link
            href={profilePath(review.username)}
            title={`View ${authorName}'s profile`}
            className="flex min-w-0 items-center gap-3 rounded-full transition hover:text-tomato"
          >
            {author}
          </Link>
        ) : (
          <span
            className={`flex min-w-0 items-center gap-3${
              deletedAuthor ? " text-ink-2/60 dark:text-paper/40" : ""
            }`}
          >
            {author}
          </span>
        )}
        {rating}
      </div>

      {body}
    </article>
  );
}
