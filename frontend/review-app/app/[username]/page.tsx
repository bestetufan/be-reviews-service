import Link from "next/link";
import { notFound, unstable_rethrow } from "next/navigation";

import EmptyState from "@/components/ui/empty-state";
import ItemPoster from "@/components/ui/item-poster";
import ProfileHeader from "@/components/ui/profile-header";
import ReviewCard from "@/components/ui/review-card";
import UserListCard from "@/components/ui/user-list-card";
import {
  currentUser,
  getItem,
  getPublicProfileByUsername,
  listUserLists,
  listUserReviews,
  listUserWatchlist,
} from "@/lib/backend";
import { formatDate, pluralize } from "@/lib/format";
import {
  profileListsPath,
  profileReviewsPath,
  profileWatchlistPath,
} from "@/lib/profile-path";

const WATCHLIST_PREVIEW = 6;
const SECTION_PREVIEW = 3;

export async function generateMetadata({
  params,
}: {
  params: Promise<{ username: string }>;
}) {
  const { username } = await params;

  try {
    const profile = await getPublicProfileByUsername(username);
    return { title: profile.username };
  } catch (error) {
    unstable_rethrow(error);
    return { title: "Profile not found" };
  }
}

export default async function PublicProfilePage({
  params,
}: {
  params: Promise<{ username: string }>;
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

  const [lists, watchlist, reviews, viewer] = await Promise.all([
    listUserLists(profile.id),
    listUserWatchlist(profile.id),
    listUserReviews(profile.id),
    currentUser(),
  ]);
  const isOwner = viewer?.id === profile.id;
  const joined = formatDate(profile.createdAt);
  const listPreviews = lists
    .filter((list) => list.items.length > 0)
    .slice(0, SECTION_PREVIEW);
  const reviewPreviews = reviews.slice(0, SECTION_PREVIEW);
  const reviewItemIds = [
    ...new Set(reviewPreviews.map((review) => review.itemId)),
  ];
  const resolvedReviewItems = await Promise.all(
    reviewItemIds.map(async (id) => {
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
  const reviewItemsById = new Map(resolvedReviewItems);

  // The owner already has dedicated screens for their own collections.
  const listsHref = isOwner ? "/lists" : profileListsPath(profile.username);
  const watchlistHref = isOwner
    ? "/watchlist"
    : profileWatchlistPath(profile.username);
  const reviewsHref = isOwner
    ? "/reviews"
    : profileReviewsPath(profile.username);

  return (
    <div className="space-y-8">
      <ProfileHeader
        username={profile.username}
        imageUrl={profile.imageUrl}
        joined={joined}
      />

      <section aria-labelledby="profile-lists" className="space-y-4">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2 id="profile-lists" className="text-xl font-black tracking-tight">
              Lists
            </h2>
            <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
              {lists.length === 0
                ? "No lists yet."
                : `${lists.length} ${pluralize(lists.length, "list")} curated by ${profile.username}.`}
            </p>
          </div>
          {lists.length > listPreviews.length ? (
            <Link
              href={listsHref}
              className="text-sm font-semibold text-tomato hover:underline"
            >
              View all
            </Link>
          ) : null}
        </div>

        {lists.length === 0 ? (
          <EmptyState
            emoji="🗂️"
            title="No lists yet"
            description={
              isOwner
                ? "Create a list and add items to it from their pages."
                : `${profile.username} has not created a list yet.`
            }
            action={
              isOwner ? (
                <Link href="/lists" className="btn btn-primary">
                  Create a list
                </Link>
              ) : undefined
            }
          />
        ) : listPreviews.length === 0 ? (
          <p className="card px-6 py-8 text-center text-sm text-ink-2 dark:text-paper/60">
            {isOwner
              ? "Your lists appear here once you add items to them."
              : `${profile.username}'s lists have no items yet.`}
          </p>
        ) : (
          <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
            {listPreviews.map((list) => (
              <li key={list.id}>
                <UserListCard list={list} owner={profile.username} />
              </li>
            ))}
          </ul>
        )}
      </section>

      <section aria-labelledby="profile-watchlist" className="space-y-4">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2
              id="profile-watchlist"
              className="text-xl font-black tracking-tight"
            >
              Watchlist
            </h2>
            <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
              {watchlist.length === 0
                ? "Nothing on the watchlist."
                : `${watchlist.length} saved ${pluralize(watchlist.length, "item")}.`}
            </p>
          </div>
          {watchlist.length > WATCHLIST_PREVIEW ? (
            <Link
              href={watchlistHref}
              className="text-sm font-semibold text-tomato hover:underline"
            >
              View all
            </Link>
          ) : null}
        </div>

        {watchlist.length === 0 ? (
          <p className="card px-6 py-8 text-center text-sm text-ink-2 dark:text-paper/60">
            Nothing saved yet.
          </p>
        ) : (
          <Link
            href={watchlistHref}
            aria-label={`View ${profile.username}'s full watchlist`}
            className="grid grid-cols-2 gap-3 sm:grid-cols-3 md:grid-cols-6"
          >
            {watchlist.slice(0, WATCHLIST_PREVIEW).map((entry) => {
              const itemName = entry.item?.name ?? `Item #${entry.itemId}`;

              return (
                <span
                  key={entry.id}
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
                </span>
              );
            })}
          </Link>
        )}
      </section>

      <section aria-labelledby="profile-reviews" className="space-y-4">
        <div className="flex flex-wrap items-end justify-between gap-2">
          <div>
            <h2
              id="profile-reviews"
              className="text-xl font-black tracking-tight"
            >
              Reviews
            </h2>
            <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
              {reviews.length === 0
                ? "No reviews yet."
                : `${reviews.length} ${pluralize(reviews.length, "review")} published.`}
            </p>
          </div>
          {reviews.length > SECTION_PREVIEW ? (
            <Link
              href={reviewsHref}
              className="text-sm font-semibold text-tomato hover:underline"
            >
              View all
            </Link>
          ) : null}
        </div>

        {reviews.length === 0 ? (
          <p className="card px-6 py-8 text-center text-sm text-ink-2 dark:text-paper/60">
            Nothing reviewed yet.
          </p>
        ) : (
          <Link
            href={reviewsHref}
            aria-label={`View all of ${profile.username}'s reviews`}
            className="block space-y-4"
          >
            {reviewPreviews.map((review) => (
              <ReviewCard
                key={review.id}
                review={review}
                item={reviewItemsById.get(review.itemId) ?? null}
                showAuthor={false}
                itemLink={false}
              />
            ))}
          </Link>
        )}
      </section>
    </div>
  );
}
