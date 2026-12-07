import { notFound, unstable_rethrow } from "next/navigation";

import UserListDetail from "@/components/ui/user-list-detail";
import {
  currentUser,
  getPublicProfileByUsername,
  listUserLists,
} from "@/lib/backend";
import { profileListsPath } from "@/lib/profile-path";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ username: string; listId: string }>;
}) {
  const { username, listId } = await params;
  const targetListId = Number(listId);

  if (!Number.isInteger(targetListId) || targetListId <= 0) {
    return { title: "List not found" };
  }

  try {
    const profile = await getPublicProfileByUsername(username);
    const lists = await listUserLists(profile.id);
    const list = lists.find((entry) => entry.id === targetListId);

    return { title: list?.name ?? "List not found" };
  } catch (error) {
    unstable_rethrow(error);
    return { title: "List not found" };
  }
}

export default async function PublicListPage({
  params,
}: {
  params: Promise<{ username: string; listId: string }>;
}) {
  const { username, listId } = await params;
  const targetListId = Number(listId);

  if (!Number.isInteger(targetListId) || targetListId <= 0) {
    notFound();
  }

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

  const lists = await listUserLists(profile.id);
  const list = lists.find((entry) => entry.id === targetListId);
  if (!list) {
    notFound();
  }

  const viewer = await currentUser();
  const isOwner = viewer?.id === profile.id;
  const backHref = isOwner ? "/lists" : profileListsPath(profile.username);
  const backLabel = isOwner ? "Your lists" : `${profile.username}'s lists`;

  return (
    <UserListDetail
      list={list}
      username={profile.username}
      isOwner={isOwner}
      backHref={backHref}
      backLabel={backLabel}
    />
  );
}
