import { notFound, redirect } from "next/navigation";

import UserListDetail from "@/components/ui/user-list-detail";
import { currentUser, listMyLists } from "@/lib/backend";

export async function generateMetadata({
  params,
}: {
  params: Promise<{ listId: string }>;
}) {
  const { listId } = await params;
  const targetListId = Number(listId);

  if (!Number.isInteger(targetListId) || targetListId <= 0) {
    return { title: "List not found" };
  }

  const user = await currentUser();
  if (!user) {
    return { title: "List not found" };
  }

  const lists = await listMyLists();
  return { title: lists.find((list) => list.id === targetListId)?.name ?? "List not found" };
}

export default async function PersonalListPage({
  params,
}: {
  params: Promise<{ listId: string }>;
}) {
  const { listId } = await params;
  const targetListId = Number(listId);

  if (!Number.isInteger(targetListId) || targetListId <= 0) {
    notFound();
  }

  const user = await currentUser();
  if (!user) {
    redirect("/");
  }

  const lists = await listMyLists();
  const list = lists.find((entry) => entry.id === targetListId);
  if (!list) {
    notFound();
  }

  return (
    <UserListDetail
      list={list}
      username={user.name}
      isOwner
      backHref="/lists"
      backLabel="Your lists"
    />
  );
}
