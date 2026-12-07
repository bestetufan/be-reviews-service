import Link from "next/link";

import UserAvatar from "@/components/ui/user-avatar";
import { pluralize } from "@/lib/format";
import type { PublicUserProfileModel } from "@/types/models";

/**
 * The accounts whose username matches the catalogue search. They are shown
 * above the items, because a visitor who typed a name is usually looking for
 * the profile rather than for a title that happens to share the word.
 */
export default function UserSearchResults({
  users,
  term,
}: {
  users: PublicUserProfileModel[];
  term: string;
}) {
  if (users.length === 0) {
    return null;
  }

  return (
    <section aria-labelledby="people-heading" className="space-y-3">
      <div>
        <h2 id="people-heading" className="text-xl font-black tracking-tight">
          People
        </h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
          {users.length} {pluralize(users.length, "profile")} matching “
          {term}”.
        </p>
      </div>

      <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
        {users.map((user) => (
          <li key={user.id}>
            <Link
              href={`/${encodeURIComponent(user.username)}`}
              className="card flex items-center gap-3 px-4 py-3 font-bold transition-colors hover:border-tomato dark:hover:border-tomato"
            >
              <UserAvatar imageUrl={user.imageUrl} username={user.username} />
              <span className="truncate">{user.username}</span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}
