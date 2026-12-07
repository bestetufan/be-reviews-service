import Link from "next/link";
import { notFound, redirect, unstable_rethrow } from "next/navigation";

import EmptyState from "@/components/ui/empty-state";
import UserListCard from "@/components/ui/user-list-card";
import {
  currentUser,
  getPublicProfileByUsername,
  listUserLists,
} from "@/lib/backend";
import { pluralize } from "@/lib/format";
import { profilePath } from "@/lib/profile-path";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ username: string }>;
}) {
  const { username } = await params;

  try {
    const profile = await getPublicProfileByUsername(username);
    return { title: `${profile.username}'s lists` };
  } catch (error) {
    unstable_rethrow(error);
    return { title: "Lists not found" };
  }
}

export default async function PublicListsPage({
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

  // This page is the public view of someone else's lists. The owner has the
  // editable /lists screen instead.
  const viewer = await currentUser();
  if (viewer?.id === profile.id) {
    redirect("/lists");
  }

  const lists = await listUserLists(profile.id);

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
          {profile.username}&apos;s lists
        </h1>
        <p className="mt-1 text-ink-2 dark:text-paper/60">
          {lists.length === 0
            ? "No lists yet."
            : `${lists.length} ${pluralize(lists.length, "list")}.`}
        </p>
      </div>

      {lists.length === 0 ? (
        <EmptyState
          emoji="🗂️"
          title="No lists yet"
          description={`${profile.username} has not created a list yet.`}
        />
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {lists.map((list) => (
            <li key={list.id}>
              <UserListCard list={list} owner={profile.username} />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
