import Link from "next/link";

import { profileListPath } from "@/lib/profile-path";
import type { UserListModel } from "@/types/models";
import DeleteListButton from "./delete-list-button";
import ItemPoster from "./item-poster";

const POSTER_PREVIEW = 6;

/**
 * A list on a shelf: its name and the first six posters. The whole card opens
 * the list, so it stays small however long the list grows. The owner also gets
 * a delete button in the card's bottom-right corner; it sits above the card's
 * stretched link so it stays clickable.
 */
export default function UserListCard({
  list,
  owner,
  canManage = false,
}: {
  list: UserListModel;
  owner: string;
  canManage?: boolean;
}) {
  const preview = list.items.slice(0, POSTER_PREVIEW);
  const href = canManage
    ? `/lists/${list.id}`
    : profileListPath(owner, list.id);

  return (
    <article className="card group relative flex h-full flex-col p-4 transition hover:border-tomato/50">
      <Link
        href={href}
        aria-label={`Open the ${list.name} list`}
        className="absolute inset-0 z-0 rounded-3xl focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-tomato"
      />

      <div className="pointer-events-none relative z-10 flex flex-1 flex-col">
        <div className="min-w-0">
          <h3 className="truncate text-lg font-bold tracking-tight transition-colors group-hover:text-tomato">
            {list.name}
          </h3>
          <p className="mt-0.5 text-xs font-semibold text-ink-2 dark:text-paper/60">
            {list.itemCount} {list.itemCount === 1 ? "item" : "items"}
          </p>
        </div>

        {preview.length > 0 ? (
          <div className="mt-3 grid grid-cols-6 gap-1.5">
            {preview.map((item) => (
              <div
                key={item.id}
                data-testid="list-poster"
                className="relative aspect-[2/3] overflow-hidden rounded-lg"
              >
                <ItemPoster
                  item={{
                    id: item.itemId,
                    name: item.name,
                    imageUrl: item.imageUrl,
                  }}
                  size="poster"
                />
              </div>
            ))}
          </div>
        ) : (
          <p className="mt-3 text-sm text-ink-2 dark:text-paper/60">
            No items yet.
          </p>
        )}
      </div>

      {canManage ? (
        <div className="relative z-10 mt-auto flex justify-end pt-3">
          <DeleteListButton listId={list.id} listName={list.name} />
        </div>
      ) : null}
    </article>
  );
}
