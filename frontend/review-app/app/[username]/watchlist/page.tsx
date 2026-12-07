import Link from "next/link";
import { notFound, redirect, unstable_rethrow } from "next/navigation";

import InfiniteList from "@/components/ui/infinite-list";
import ItemPoster from "@/components/ui/item-poster";
import ListSearch from "@/components/ui/list-search";
import {
  currentUser,
  getPublicProfileByUsername,
  listUserWatchlist,
} from "@/lib/backend";
import { pluralize } from "@/lib/format";
import { matchesListSearch, parseListSearch } from "@/lib/list-search";
import { profilePath, profileWatchlistPath } from "@/lib/profile-path";
import { WATCHLIST_BATCH_SIZE } from "@/lib/watchlist-list";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ username: string }>;
}) {
  const { username } = await params;

  try {
    const profile = await getPublicProfileByUsername(username);
    return { title: `${profile.username}'s watchlist` };
  } catch (error) {
    unstable_rethrow(error);
    return { title: "Watchlist not found" };
  }
}

export default async function PublicWatchlistPage({
  params,
  searchParams,
}: {
  params: Promise<{ username: string }>;
  searchParams: Promise<{ q?: string }>;
}) {
  const { username } = await params;

  let profile;
  try {
    profile = await getPublicProfileByUsername(username);
  } catch (error) {
    unstable_rethrow(error);
    profile = null;
  }
  if (!profile) {
    notFound();
  }

  // This page is the public view of someone else's watchlist. The owner has
  // the editable /watchlist screen instead.
  const viewer = await currentUser();
  if (viewer?.id === profile.id) {
    redirect("/watchlist");
  }

  const [{ q }, watchlist] = await Promise.all([
    searchParams,
    listUserWatchlist(profile.id),
  ]);
  const search = parseListSearch(q);
  const matching = watchlist.filter((entry) =>
    matchesListSearch(
      [entry.item?.name, entry.item?.description, entry.item?.categoryName],
      search
    )
  );

  return (
    <div className="space-y-6">
      <Link
        href={profilePath(profile.username)}
        className="inline-flex items-center gap-1 text-sm font-semibold text-ink-2 hover:text-tomato dark:text-paper/60 dark:hover:text-tomato"
      >
        ← {profile.username}
      </Link>

      <div>
        <h1 className="text-3xl font-black tracking-tight">
          {profile.username}&apos;s watchlist
        </h1>
        <p className="mt-1 text-ink-2 dark:text-paper/60">
          {watchlist.length === 0
            ? "Nothing on the watchlist."
            : search
              ? `${matching.length} of ${watchlist.length} saved ${pluralize(watchlist.length, "item")} ${pluralize(matching.length, "matches", "match")} “${search}”.`
              : `${watchlist.length} saved ${pluralize(watchlist.length, "item")}.`}
        </p>
      </div>

      {watchlist.length === 0 ? (
        <p className="card px-6 py-10 text-center text-sm text-ink-2 dark:text-paper/60">
          {profile.username} has not saved anything yet.
        </p>
      ) : (
        <div className="space-y-4">
          <ListSearch
            action={profileWatchlistPath(profile.username)}
            defaultValue={search}
            label={`Search ${profile.username}'s watchlist`}
            placeholder="Search watchlist…"
          />

          {matching.length === 0 ? (
            <p className="card px-6 py-10 text-center text-sm text-ink-2 dark:text-paper/60">
              No item on {profile.username}&apos;s watchlist matches “{search}”.
            </p>
          ) : (
            <InfiniteList
              key={search ?? ""}
              className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6"
              batchSize={WATCHLIST_BATCH_SIZE}
            >
              {matching.map((entry) => {
                const itemName = entry.item?.name ?? `Item #${entry.itemId}`;

                return (
                  <li key={entry.id}>
                    <Link
                      href={`/items/${entry.itemId}`}
                      aria-label={itemName}
                      title={itemName}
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
                  </li>
                );
              })}
            </InfiniteList>
          )}
        </div>
      )}
    </div>
  );
}
