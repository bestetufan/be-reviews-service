import Link from "next/link";
import { notFound, unstable_rethrow } from "next/navigation";

import AddToList from "@/components/ui/add-to-list";
import ItemPoster from "@/components/ui/item-poster";
import Rating from "@/components/ui/rating";
import ReviewCard from "@/components/ui/review-card";
import ReviewForm from "@/components/ui/review-form";
import WatchlistButton from "@/components/ui/watchlist-button";
import {
  currentUser,
  getItem,
  getItemReviews,
  isWatched,
  listMyLists,
} from "@/lib/backend";
import { formatDate, pluralize } from "@/lib/format";
import { hasAdminRole } from "@/lib/roles";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  const itemId = Number(id);

  if (!Number.isInteger(itemId) || itemId <= 0) {
    return { title: "Item not found" };
  }

  try {
    const item = await getItem(itemId);
    return { title: item.name };
  } catch (error) {
    unstable_rethrow(error);
    return { title: "Item not found" };
  }
}

export default async function ItemPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const { id } = await params;
  const itemId = Number(id);

  if (!Number.isInteger(itemId) || itemId <= 0) {
    notFound();
  }

  let item;
  try {
    item = await getItem(itemId);
  } catch (error) {
    unstable_rethrow(error);
    item = null;
  }
  if (!item) {
    notFound();
  }

  const [reviews, user, watched] = await Promise.all([
    getItemReviews(itemId),
    currentUser(),
    isWatched(itemId),
  ]);
  const myLists = user ? await listMyLists() : [];

  const average =
    item.averageRating ??
    (reviews.length > 0
      ? reviews.reduce((total, review) => total + review.rating, 0) /
        reviews.length
      : 0);
  const reviewCount = item.reviewCount ?? reviews.length;
  const orderedReviews = user
    ? [...reviews].sort(
        (left, right) =>
          Number(right.userId === user.id) - Number(left.userId === user.id)
      )
    : reviews;
  const myReview = user
    ? reviews.find((review) => review.userId === user.id)
    : undefined;
  const canManageCatalogue = hasAdminRole(user?.role);
  const releaseDate = formatDate(item.releaseDate);

  return (
    <div className="space-y-8">
      <Link
        href="/"
        className="inline-flex items-center gap-1 text-sm font-semibold text-ink-2 hover:text-tomato dark:text-paper/60 dark:hover:text-tomato"
      >
        ← Back to everything
      </Link>

      <header className="card relative overflow-hidden px-6 py-8 sm:px-8">
        <ItemPoster item={item} size="hero" />

        <div className="relative flex min-h-[20rem] flex-col pr-[36%]">
          <div className="flex flex-wrap items-center gap-2">
            <Link
              href={`/?categoryId=${item.categoryId}#browse`}
              className="chip no-underline"
            >
              {item.categoryName}
            </Link>
            {releaseDate ? (
              <span className="text-xs font-semibold text-ink-2/70 dark:text-paper/40">
                {releaseDate}
              </span>
            ) : null}
          </div>

          <h1 className="mt-4 text-3xl font-black tracking-tight sm:text-4xl">
            {item.name}
          </h1>

          {item.description ? (
            <p className="mt-3 text-lg leading-7 text-ink-2 dark:text-paper/70">
              {item.description}
            </p>
          ) : null}

          {item.genres.length > 0 ? (
            <div className="mt-3 flex flex-wrap items-center gap-2">
              <span className="text-xs font-bold tracking-[0.14em] text-ink-2 uppercase dark:text-paper/50">
                Genres
              </span>
              {item.genres.map((genre) => (
                <Link
                  key={genre}
                  href={`/?categoryId=${item.categoryId}&genre=${encodeURIComponent(genre)}#browse`}
                  className="chip no-underline"
                >
                  {genre}
                </Link>
              ))}
            </div>
          ) : null}

          <div className="mt-auto flex flex-col items-start gap-4 pt-6">
            <div className="flex items-center gap-2 rounded-2xl bg-paper-2 px-3 py-2 dark:bg-night">
              <Rating value={average} size="md" />
              <span className="text-sm font-bold">
                {reviewCount > 0 ? average.toFixed(1) : "—"}
              </span>
              <span className="text-sm text-ink-2 dark:text-paper/60">
                ({reviewCount} {pluralize(reviewCount, "review")})
              </span>
            </div>

            <div className="flex flex-wrap items-center gap-3">
              {user ? (
                <WatchlistButton
                  itemId={item.id}
                  watched={watched}
                  formClassName="w-auto"
                />
              ) : (
                <Link href="/login" className="btn btn-ghost whitespace-nowrap">
                  Sign in to save it
                </Link>
              )}

              <a href="#review-form" className="btn btn-ghost whitespace-nowrap">
                Write a review
              </a>

              {user ? <AddToList itemId={item.id} lists={myLists} /> : null}

              {canManageCatalogue ? (
                <Link
                  href={`/admin/items/${item.id}`}
                  className="btn btn-ghost whitespace-nowrap"
                >
                  Edit item
                </Link>
              ) : null}
            </div>
          </div>
        </div>
      </header>

      <div className="grid gap-8 lg:grid-cols-[1.6fr_1fr] lg:items-start">
        <section aria-labelledby="reviews-heading" className="space-y-4">
          <h2 id="reviews-heading" className="text-xl font-black tracking-tight">
            What people think
          </h2>

          {reviews.length === 0 ? (
            <div className="card px-6 py-10 text-center">
              <p className="text-2xl" aria-hidden="true">
                ✍️
              </p>
              <p className="mt-2 font-bold">No reviews yet.</p>
              <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
                Be the first to say something useful.
              </p>
            </div>
          ) : (
            <div className="space-y-4">
              {orderedReviews.map((review) => (
                <ReviewCard
                  key={review.id}
                  review={review}
                  mine={Boolean(user && review.userId === user.id)}
                />
              ))}
            </div>
          )}
        </section>

        <aside id="review-form" className="card px-5 py-6 lg:sticky lg:top-24">
          {!user ? (
            <div className="space-y-3">
              <h2 className="text-lg font-black tracking-tight">
                Have an opinion?
              </h2>
              <p className="text-sm leading-6 text-ink-2 dark:text-paper/70">
                Sign in to publish a review and keep a watchlist.
              </p>
              <Link href="/login" className="btn btn-primary w-full">
                Sign in to review
              </Link>
            </div>
          ) : myReview ? (
            <div className="space-y-3">
              <h2 className="text-lg font-black tracking-tight">
                You already reviewed this
              </h2>
              <p className="text-sm leading-6 text-ink-2 dark:text-paper/70">
                One review per person keeps the shelf honest. Edit or delete
                yours from your reviews page.
              </p>
              <Link href="/reviews" className="btn btn-ghost w-full">
                Go to my reviews
              </Link>
            </div>
          ) : (
            <>
              <h2 className="text-lg font-black tracking-tight">Your take</h2>
              <p className="mt-1 mb-4 text-sm text-ink-2 dark:text-paper/70">
                Short and specific beats long and vague.
              </p>
              <ReviewForm itemId={item.id} />
            </>
          )}
        </aside>
      </div>
    </div>
  );
}
