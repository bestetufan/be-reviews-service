import Link from "next/link";
import { redirect } from "next/navigation";

import EmptyState from "@/components/ui/empty-state";
import InfiniteList from "@/components/ui/infinite-list";
import ItemPoster from "@/components/ui/item-poster";
import WatchlistToolbar from "@/components/ui/watchlist-toolbar";
import { toggleWatchlistAction } from "@/app/actions";
import { currentUser, listMyReviews, listMyWatchlist } from "@/lib/backend";
import {
  countActiveWatchlistFilters,
  filterAndSortWatchlist,
  parseWatchlistFilters,
  WATCHLIST_BATCH_SIZE,
} from "@/lib/watchlist-list";

export const metadata = { title: "Watchlist" };

type WatchlistSearchParams = {
  categoryId?: string;
  release?: string;
  reviewed?: string;
  sort?: string;
  q?: string;
};

export default async function WatchlistPage({
  searchParams,
}: {
  searchParams: Promise<WatchlistSearchParams>;
}) {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }

  const [watchlist, reviews, params] = await Promise.all([
    listMyWatchlist(),
    listMyReviews(),
    searchParams,
  ]);
  const filters = parseWatchlistFilters(params);
  const reviewedItemIds = new Set(reviews.map((review) => review.itemId));
  const entries = filterAndSortWatchlist(
    watchlist,
    reviewedItemIds,
    filters
  );
  const categories = [
    ...new Map(
      watchlist
        .filter((entry) => entry.item)
        .map((entry) => [
          entry.item!.categoryId,
          entry.item!.categoryName,
        ])
    ),
  ]
    .map(([id, name]) => ({ id, name }))
    .sort((left, right) => left.name.localeCompare(right.name));
  const activeFilterCount = countActiveWatchlistFilters(filters);
  const isFiltered = activeFilterCount > 0 || filters.search !== undefined;
  const listKey = [
    filters.sort,
    filters.search,
    filters.categoryId,
    filters.release,
    filters.reviewed,
  ].join("|");

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-3xl font-black tracking-tight">Your watchlist</h1>
          <p className="mt-1 text-ink-2 dark:text-paper/60">
            {watchlist.length === 0
              ? "Nothing saved yet."
              : isFiltered
                ? `${entries.length} of ${watchlist.length} saved ${watchlist.length === 1 ? "item" : "items"} match.`
                : `${watchlist.length} saved ${watchlist.length === 1 ? "item" : "items"}.`}
          </p>
        </div>
        <Link href="/" className="btn btn-ghost">
          Find something else
        </Link>
      </div>

      {watchlist.length === 0 ? (
        <EmptyState
          emoji="🍿"
          title="Your watchlist is empty"
          description="Save an item from its page and it will wait for you here."
          action={
            <Link href="/" className="btn btn-primary">
              Browse the shelf
            </Link>
          }
        />
      ) : (
        <>
          <WatchlistToolbar
            sort={filters.sort}
            filters={filters}
            categories={categories}
            activeFilterCount={activeFilterCount}
          />

          {entries.length === 0 ? (
            <EmptyState
              emoji="🔍"
              title="No items match these filters"
              description="Try a different search, category, release date, or review status."
              action={
                <Link href="/watchlist" className="btn btn-primary">
                  Clear filters
                </Link>
              }
            />
          ) : (
            <InfiniteList
              key={listKey}
              className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6"
              batchSize={WATCHLIST_BATCH_SIZE}
            >
              {entries.map((entry) => {
                const itemName = entry.item?.name ?? `Item #${entry.itemId}`;
                const reviewed = reviewedItemIds.has(entry.itemId);

                return (
                  <li
                    key={entry.id}
                    className="relative overflow-hidden rounded-2xl"
                  >
                    <Link
                      href={`/items/${entry.itemId}`}
                      aria-label={itemName}
                      className="card relative block aspect-[2/3] overflow-hidden p-0"
                    >
                      <ItemPoster
                        item={{
                          id: entry.itemId,
                          name: itemName,
                          imageUrl: entry.item?.imageUrl ?? null,
                        }}
                        size="poster"
                      />
                    </Link>

                    {reviewed ? (
                      <span className="absolute top-2 left-2 z-10 rounded-full bg-teal-2/95 px-2 py-1 text-[0.65rem] font-bold text-teal shadow-sm dark:bg-night/90 dark:text-teal-lite">
                        Reviewed
                      </span>
                    ) : null}
                    <form
                      action={toggleWatchlistAction}
                      className="absolute top-2 right-2 z-10"
                    >
                      <input
                        type="hidden"
                        name="itemId"
                        value={entry.itemId}
                      />
                      <input type="hidden" name="intent" value="remove" />
                      <button
                        type="submit"
                        aria-label={`Remove ${itemName} from watchlist`}
                        title="Remove from watchlist"
                        className="grid size-8 place-items-center rounded-full bg-ink/80 text-lg font-bold text-white shadow-sm transition hover:bg-tomato"
                      >
                        ×
                      </button>
                    </form>
                  </li>
                );
              })}
            </InfiniteList>
          )}
        </>
      )}
    </div>
  );
}
