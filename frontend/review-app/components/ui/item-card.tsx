import Link from "next/link";

import AddToList from "@/components/ui/add-to-list";
import ItemPoster from "@/components/ui/item-poster";
import WatchlistButton from "@/components/ui/watchlist-button";
import { formatYear } from "@/lib/format";
import type { ItemModel, UserListModel } from "@/types/models";

export default function ItemCard({
  item,
  searchQuery,
  signedIn,
  watched,
  lists = [],
}: {
  item: ItemModel;
  searchQuery: string;
  signedIn: boolean;
  watched: boolean;
  lists?: UserListModel[];
}) {
  const year = formatYear(item.releaseDate);
  const categoryParams = new URLSearchParams({
    categoryId: String(item.categoryId),
  });
  if (searchQuery) {
    categoryParams.set("search", searchQuery);
  }

  return (
    <article className="card group relative flex min-h-[24rem] h-full flex-col overflow-hidden p-5 transition duration-200 hover:-translate-y-0.5 hover:border-tomato/50 lg:min-h-[28rem]">
      <ItemPoster item={item} />

      {signedIn ? (
        <div className="absolute top-3 right-3 z-20">
          <AddToList itemId={item.id} lists={lists} variant="icon" />
        </div>
      ) : null}

      <div className="relative z-10 flex flex-wrap items-center gap-2">
        <Link
          href={`/?${categoryParams.toString()}#browse`}
          className="chip no-underline"
        >
          {item.categoryName}
        </Link>
        {year ? (
          <span className="chip cursor-default">
            {year}
          </span>
        ) : null}
      </div>

      <Link
        href={`/items/${item.id}`}
        className="relative z-10 flex flex-1 flex-col no-underline"
      >
        <h3 className="mt-4 text-xl leading-tight font-bold tracking-tight transition-colors group-hover:text-tomato">
          {item.name}
        </h3>

        <span className="mt-auto flex h-10 items-center text-sm font-bold text-teal no-underline dark:text-teal-lite">
          Read the reviews
          <span aria-hidden="true" className="ml-1 inline-block transition-transform group-hover:translate-x-0.5">
            →
          </span>
        </span>
      </Link>

      {signedIn ? (
        <div className="relative z-10 mt-3 h-10">
          <WatchlistButton
            itemId={item.id}
            watched={watched}
            className="btn-sm h-full w-full"
          />
        </div>
      ) : null}
    </article>
  );
}
