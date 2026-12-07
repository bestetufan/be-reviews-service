import Link from "next/link";

import EmptyState from "@/components/ui/empty-state";
import ItemPoster from "@/components/ui/item-poster";
import Rating from "@/components/ui/rating";
import { toggleListItemAction } from "@/app/actions";
import { formatDate, pluralize } from "@/lib/format";
import type { UserListModel } from "@/types/models";

export default function UserListDetail({
  list,
  username,
  isOwner,
  backHref,
  backLabel,
}: {
  list: UserListModel;
  username: string;
  isOwner: boolean;
  backHref: string;
  backLabel: string;
}) {
  const created = formatDate(list.createdAt);

  return (
    <div className="space-y-6">
      <Link
        href={backHref}
        className="inline-flex items-center gap-1 text-sm font-semibold text-ink-2 hover:text-tomato dark:text-paper/60 dark:hover:text-tomato"
      >
        ← {backLabel}
      </Link>

      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-3xl font-black tracking-tight">{list.name}</h1>
          <p className="mt-1 text-ink-2 dark:text-paper/60">
            {list.itemCount} {pluralize(list.itemCount, "item")}
            {created ? ` · created ${created}` : ""}
          </p>
        </div>
        <Link href="/" className="btn btn-ghost">
          Find something else
        </Link>
      </div>

      {list.items.length === 0 ? (
        <EmptyState
          emoji="🍿"
          title="This list is empty"
          description={
            isOwner
              ? "Open an item and use “Add to list” to fill it."
              : `${username} has not added anything yet.`
          }
          action={
            isOwner ? (
              <Link href="/" className="btn btn-primary">
                Browse the shelf
              </Link>
            ) : undefined
          }
        />
      ) : (
        <ul className="grid grid-cols-2 gap-4 sm:grid-cols-3 md:grid-cols-4 lg:grid-cols-6">
          {list.items.map((item) => (
            <li key={item.id} className="relative space-y-2">
              <Link
                href={`/items/${item.itemId}`}
                aria-label={item.name}
                className="card relative block aspect-[2/3] overflow-hidden p-0"
              >
                <ItemPoster
                  item={{
                    id: item.itemId,
                    name: item.name,
                    imageUrl: item.imageUrl,
                  }}
                  size="poster"
                />
              </Link>

              {isOwner ? (
                <form
                  action={toggleListItemAction}
                  className="absolute top-2 right-2 z-10"
                >
                  <input type="hidden" name="listId" value={list.id} />
                  <input type="hidden" name="itemId" value={item.itemId} />
                  <input type="hidden" name="intent" value="remove" />
                  <button
                    type="submit"
                    aria-label={`Remove ${item.name} from ${list.name}`}
                    title="Remove from list"
                    className="grid size-8 place-items-center rounded-full bg-ink/80 text-lg font-bold text-white shadow-sm transition hover:bg-tomato"
                  >
                    ×
                  </button>
                </form>
              ) : null}

              <div className="px-1">
                <Link
                  href={`/items/${item.itemId}`}
                  className="line-clamp-2 text-sm leading-5 font-bold hover:text-tomato"
                >
                  {item.name}
                </Link>
                <div className="mt-1 flex items-center justify-between gap-2">
                  <span className="truncate text-xs text-ink-2 dark:text-paper/60">
                    {item.categoryName}
                  </span>
                  {item.reviewCount > 0 ? (
                    <span className="flex shrink-0 items-center gap-1 text-xs font-semibold">
                      <Rating value={item.averageRating} />
                      {item.averageRating.toFixed(1)}
                    </span>
                  ) : null}
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
