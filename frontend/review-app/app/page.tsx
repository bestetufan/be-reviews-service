import Link from "next/link";
import { redirect } from "next/navigation";

import CategoryPills from "@/components/ui/category-pills";
import EmptyState from "@/components/ui/empty-state";
import GenrePills from "@/components/ui/genre-pills";
import ItemCard from "@/components/ui/item-card";
import ItemSearchProvider from "@/components/ui/item-search-provider";
import Pagination from "@/components/ui/pagination";
import SearchForm from "@/components/ui/search-form";
import UserSearchResults from "@/components/ui/user-search-results";
import {
  PAGE_SIZE,
  currentUser,
  countItems,
  listCategories,
  listItemGenres,
  listItems,
  listMyLists,
  listMyWatchlist,
  searchUsers,
} from "@/lib/backend";
import { pluralize } from "@/lib/format";
import { hasAdminRole } from "@/lib/roles";
import {
  hasSameGenreSelection,
  parseGenreSelection,
  resolveGenreSelection,
} from "@/lib/genre-filters";

type HomeSearchParams = {
  search?: string;
  categoryId?: string;
  page?: string;
  genre?: string | string[];
};

export default async function Home({
  searchParams,
}: {
  searchParams: Promise<HomeSearchParams>;
}) {
  const { search, categoryId, page, genre } = await searchParams;

  const searchQuery = typeof search === "string" ? search.trim() : "";
  const requestedGenres = parseGenreSelection(genre);
  const parsedCategoryId = Number(categoryId);
  const activeCategoryId =
    Number.isInteger(parsedCategoryId) && parsedCategoryId > 0
      ? parsedCategoryId
      : undefined;
  const parsedPage = Number(page);
  const requestedPage =
    Number.isInteger(parsedPage) && parsedPage > 0 ? parsedPage : 1;

  // Without a category there is no genre filter, and the API is not asked for
  // the full catalogue just to hide it.
  const [categories, user, genres, people] = await Promise.all([
    listCategories(),
    currentUser(),
    activeCategoryId ? listItemGenres(activeCategoryId) : Promise.resolve([]),
    searchQuery ? searchUsers(searchQuery) : Promise.resolve([]),
  ]);
  const selectedGenres = activeCategoryId
    ? resolveGenreSelection(requestedGenres, genres)
    : [];

  if (!hasSameGenreSelection(requestedGenres, selectedGenres)) {
    const params = new URLSearchParams();
    if (activeCategoryId) {
      params.set("categoryId", String(activeCategoryId));
    }
    for (const selectedGenre of selectedGenres) {
      params.append("genre", selectedGenre);
    }
    if (searchQuery) {
      params.set("search", searchQuery);
    }
    if (requestedPage > 1) {
      params.set("page", String(requestedPage));
    }
    const query = params.toString();
    redirect(`/${query ? `?${query}` : ""}#browse`);
  }

  const totalItems = await countItems(
    searchQuery || undefined,
    activeCategoryId,
    selectedGenres
  );
  const totalPages = Math.max(1, Math.ceil(totalItems / PAGE_SIZE));
  const pageIndex = Math.min(requestedPage, totalPages);
  const [items, watchlist, myLists] = await Promise.all([
    listItems(
      searchQuery || undefined,
      activeCategoryId,
      pageIndex,
      PAGE_SIZE,
      selectedGenres
    ),
    user ? listMyWatchlist() : Promise.resolve([]),
    user ? listMyLists() : Promise.resolve([]),
  ]);
  const watchedItemIds = new Set(watchlist.map((entry) => entry.itemId));

  const canManageCatalogue = hasAdminRole(user?.role);

  const activeCategory = categories.find(
    (category) => category.id === activeCategoryId
  );
  const isFiltered = Boolean(
    searchQuery || activeCategoryId || selectedGenres.length
  );

  return (
    <ItemSearchProvider
      search={searchQuery}
      categoryId={activeCategoryId}
      genres={selectedGenres}
    >
      <div className="space-y-6">
        <section className="relative overflow-hidden rounded-[1.75rem] border border-edge bg-white/70 px-5 py-6 sm:px-8 sm:py-8 dark:border-edge-dark dark:bg-night-2/70">
          <div className="pointer-events-none absolute -top-20 -right-16 size-52 rounded-full bg-honey/30 blur-3xl dark:bg-honey/10" />
          <div className="relative grid gap-5 lg:grid-cols-[1.5fr_1fr] lg:items-end">
            <div>
              <span className="chip">No sponsored takes, ever</span>
              <h1 className="mt-3 max-w-2xl text-3xl leading-[1.05] font-black tracking-tight sm:text-4xl">
                Reviews that actually{" "}
                <span className="relative inline-block text-tomato">
                  say it
                  <svg
                    viewBox="0 0 200 12"
                    preserveAspectRatio="none"
                    className="absolute -bottom-1 left-0 h-2.5 w-full text-tomato/70"
                    aria-hidden="true"
                  >
                    <path
                      d="M2 8c40-6 80-6 120-2s60 2 76-2"
                      fill="none"
                      stroke="currentColor"
                      strokeWidth="3"
                      strokeLinecap="round"
                    />
                  </svg>
                </span>
                .
              </h1>
              <p className="mt-2 max-w-xl text-base leading-6 text-ink-2 dark:text-paper/70">
                Films, games, books and more — read what real people think about them,
                then leave a review of your own.
              </p>
            </div>

            <div className="lg:pb-0.5">
              <SearchForm />
            </div>
          </div>
        </section>

        <section
          id="browse"
          aria-labelledby="browse-heading"
          className="scroll-mt-20 space-y-5"
        >
          <div className="flex flex-wrap items-end justify-between gap-3">
            <div>
              <h2
                id="browse-heading"
                className="text-2xl font-black tracking-tight"
              >
                {activeCategory ? activeCategory.name : "Browse everything"}
              </h2>
              <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
                {isFiltered
                  ? `${totalItems} ${pluralize(totalItems, "match", "matches")} for your filter`
                  : `${totalItems} ${pluralize(totalItems, "item")} on the shelf`}
              </p>
            </div>
            {canManageCatalogue ? (
              <Link href="/admin/items" className="btn btn-ghost">
                + Add an item
              </Link>
            ) : null}
          </div>

          <CategoryPills
            categories={categories}
            activeId={activeCategoryId}
            selectedGenres={selectedGenres}
          />

          <GenrePills
            genres={genres}
            selectedGenres={selectedGenres}
            categoryId={activeCategoryId}
          />

          <UserSearchResults users={people} term={searchQuery} />

          {items.length === 0 ? (
            <EmptyState
              emoji="🧭"
              title="Nothing here yet"
              description={
                isFiltered
                  ? "No item matches that search. Try a different word, or browse everything."
                  : canManageCatalogue
                    ? "The shelf is empty. Add the first film, game, book or something else and start the conversation."
                    : "The shelf is empty. An administrator fills it, then everyone can review what is on it."
              }
              action={
                isFiltered ? (
                  <Link href="/" className="btn btn-primary">
                    Clear the filter
                  </Link>
                ) : canManageCatalogue ? (
                  <Link href="/admin/items" className="btn btn-primary">
                    Add the first item
                  </Link>
                ) : undefined
              }
            />
          ) : (
            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              {items.map((item) => (
                <ItemCard
                  key={item.id}
                  item={item}
                  searchQuery={searchQuery}
                  signedIn={Boolean(user)}
                  watched={watchedItemIds.has(item.id)}
                  lists={myLists}
                />
              ))}
            </div>
          )}

          <Pagination
            basePath="/"
            query={{
              search: searchQuery || undefined,
              categoryId: activeCategoryId ? String(activeCategoryId) : undefined,
              genre: selectedGenres,
            }}
            pageIndex={pageIndex}
            totalPages={totalPages}
            hash="#browse"
          />
        </section>
      </div>
    </ItemSearchProvider>
  );
}
