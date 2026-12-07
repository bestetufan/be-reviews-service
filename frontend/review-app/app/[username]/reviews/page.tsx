import Link from "next/link";
import { notFound, redirect, unstable_rethrow } from "next/navigation";

import InfiniteList from "@/components/ui/infinite-list";
import ListSearch from "@/components/ui/list-search";
import ReviewCard from "@/components/ui/review-card";
import {
  currentUser,
  getItem,
  getPublicProfileByUsername,
  listUserReviews,
} from "@/lib/backend";
import { pluralize } from "@/lib/format";
import { parseListSearch } from "@/lib/list-search";
import { profilePath, profileReviewsPath } from "@/lib/profile-path";
import { filterReviewList, REVIEW_BATCH_SIZE } from "@/lib/review-list";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ username: string }>;
}) {
  const { username } = await params;

  try {
    const profile = await getPublicProfileByUsername(username);
    return { title: `${profile.username}'s reviews` };
  } catch (error) {
    unstable_rethrow(error);
    return { title: "Reviews not found" };
  }
}

export default async function PublicReviewsPage({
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

  // This page is the public view of someone else's reviews. The owner has the
  // editable /reviews screen instead.
  const viewer = await currentUser();
  if (viewer?.id === profile.id) {
    redirect("/reviews");
  }

  const [{ q }, reviews] = await Promise.all([
    searchParams,
    listUserReviews(profile.id),
  ]);
  const search = parseListSearch(q);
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
  const matching = filterReviewList(list, { search });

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
          {profile.username}&apos;s reviews
        </h1>
        <p className="mt-1 text-ink-2 dark:text-paper/60">
          {reviews.length === 0
            ? "No reviews yet."
            : search
              ? `${matching.length} of ${reviews.length} ${pluralize(reviews.length, "review")} ${pluralize(matching.length, "matches", "match")} “${search}”.`
              : `${reviews.length} ${pluralize(reviews.length, "review")} published.`}
        </p>
      </div>

      {reviews.length === 0 ? (
        <p className="card px-6 py-10 text-center text-sm text-ink-2 dark:text-paper/60">
          {profile.username} has not reviewed anything yet.
        </p>
      ) : (
        <div className="space-y-4">
          <ListSearch
            action={profileReviewsPath(profile.username)}
            defaultValue={search}
            label={`Search ${profile.username}'s reviews`}
            placeholder="Search reviews…"
          />

          {matching.length === 0 ? (
            <p className="card px-6 py-10 text-center text-sm text-ink-2 dark:text-paper/60">
              No review by {profile.username} matches “{search}”.
            </p>
          ) : (
            <InfiniteList
              key={search ?? ""}
              className="space-y-4"
              batchSize={REVIEW_BATCH_SIZE}
            >
              {matching.map(({ review, item }) => (
                <li key={review.id}>
                  <ReviewCard
                    review={review}
                    item={item}
                    showAuthor={false}
                  />
                </li>
              ))}
            </InfiniteList>
          )}
        </div>
      )}
    </div>
  );
}
