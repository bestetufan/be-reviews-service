import Link from "next/link";
import { redirect, unstable_rethrow } from "next/navigation";

import DeleteReviewButton from "@/components/ui/delete-review-button";
import EmptyState from "@/components/ui/empty-state";
import InfiniteList from "@/components/ui/infinite-list";
import ItemPoster from "@/components/ui/item-poster";
import Rating from "@/components/ui/rating";
import ReviewEditPanel from "@/components/ui/review-edit-panel";
import ReviewToolbar from "@/components/ui/review-toolbar";
import { currentUser, getItem, listMyReviews } from "@/lib/backend";
import { formatDate, pluralize } from "@/lib/format";
import {
  countActiveReviewFilters,
  filterReviewList,
  parseReviewFilters,
  parseReviewSort,
  REVIEW_BATCH_SIZE,
  reviewFilterOptions,
  reviewListHref,
  sortReviewList,
} from "@/lib/review-list";

export const metadata = { title: "My reviews" };

type MyReviewsSearchParams = {
  sort?: string;
  categoryId?: string;
  year?: string;
  rating?: string;
  q?: string;
};

export default async function MyReviewsPage({
  searchParams,
}: {
  searchParams: Promise<MyReviewsSearchParams>;
}) {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }

  const params = await searchParams;
  const sort = parseReviewSort(params.sort);
  const filters = parseReviewFilters(params);

  const reviews = await listMyReviews();
  const itemIds = [...new Set(reviews.map((review) => review.itemId))];
  const resolved = await Promise.all(
    itemIds.map(async (id) => {
      let item;
      try {
        item = await getItem(id);
      } catch (error) {
        unstable_rethrow(error);
        item = null;
      }
      return [id, item] as const;
    })
  );
  const itemsById = new Map(resolved);

  const list = reviews.map((review) => ({
    review,
    item: itemsById.get(review.itemId) ?? null,
  }));
  const options = reviewFilterOptions(list);
  const matching = sortReviewList(filterReviewList(list, filters), sort);
  const activeFilterCount = countActiveReviewFilters(filters);
  const isFiltered = activeFilterCount > 0 || filters.search !== undefined;
  const listKey = [
    sort,
    filters.search,
    filters.categoryId,
    filters.year,
    filters.rating,
  ].join("|");

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-3xl font-black tracking-tight">Your reviews</h1>
          <p className="mt-1 text-ink-2 dark:text-paper/60">
            {reviews.length === 0
              ? "You have not written anything yet."
              : isFiltered
                ? `${matching.length} of ${reviews.length} ${pluralize(reviews.length, "review")} ${pluralize(matching.length, "matches", "match")} your search and filters.`
                : `${reviews.length} ${pluralize(reviews.length, "review")} published.`}
          </p>
        </div>
        <Link href="/" className="btn btn-ghost">
          Review something new
        </Link>
      </div>

      {reviews.length === 0 ? (
        <EmptyState
          emoji="🖊️"
          title="No reviews yet"
          description="Pick something you have opinions about and write the first one."
          action={
            <Link href="/" className="btn btn-primary">
              Browse the shelf
            </Link>
          }
        />
      ) : (
        <div id="reviews" className="scroll-mt-20 space-y-4">
          <ReviewToolbar
            sort={sort}
            filters={filters}
            options={options}
            activeFilterCount={activeFilterCount}
          />

          {matching.length === 0 ? (
            <EmptyState
              emoji="🔍"
              title="No review matches"
              description="No review matches that search, category, year and rating together. Clear the filters or change one of them."
              action={
                <Link
                  href={reviewListHref(sort, {})}
                  className="btn btn-primary"
                >
                  Clear the filters
                </Link>
              }
            />
          ) : (
            <InfiniteList
              key={listKey}
              className="space-y-4"
              batchSize={REVIEW_BATCH_SIZE}
            >
              {matching.map(({ review, item }) => (
                <li key={review.id} className="card px-5 py-5">
                  <div className="flex gap-4">
                    <div className="w-20 shrink-0 sm:w-24">
                      <div className="relative aspect-[2/3] overflow-hidden rounded-xl">
                        <ItemPoster
                          item={{
                            id: review.itemId,
                            name: item?.name ?? `Item #${review.itemId}`,
                            imageUrl: item?.imageUrl ?? null,
                          }}
                          size="poster"
                        />
                      </div>
                    </div>

                    <div className="min-w-0 flex-1">
                      <div className="flex flex-wrap items-center justify-between gap-2">
                        <div className="flex flex-wrap items-center gap-2">
                          <Link
                            href={`/items/${review.itemId}`}
                            className="chip"
                            title="Open the item"
                          >
                            {item?.name ?? `Item #${review.itemId}`}
                          </Link>
                          <span className="text-xs font-semibold text-ink-2 dark:text-paper/60">
                            Reviewed {formatDate(review.createdAt)}
                          </span>
                        </div>
                        <Rating value={review.rating} />
                      </div>

                      <h2 className="mt-3 text-lg font-bold tracking-tight">
                        {review.title}
                      </h2>
                      {review.review ? (
                        <p className="mt-1 text-sm leading-6 text-ink-2 dark:text-paper/70">
                          {review.review}
                        </p>
                      ) : null}

                      <div className="mt-4 border-t border-edge pt-4 dark:border-edge-dark">
                        <ReviewEditPanel
                          review={review}
                          actions={
                            <DeleteReviewButton
                              reviewId={review.id}
                              itemId={review.itemId}
                            />
                          }
                        />
                      </div>
                    </div>
                  </div>
                </li>
              ))}
            </InfiniteList>
          )}
        </div>
      )}
    </div>
  );
}
