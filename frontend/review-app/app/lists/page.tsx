import { redirect } from "next/navigation";

import ListWorkspace from "@/components/ui/list-workspace";
import { currentUser, listMyLists } from "@/lib/backend";

export const metadata = { title: "Your lists" };

export default async function ListsPage() {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }

  const lists = await listMyLists();

  return <ListWorkspace lists={lists} username={user.name} />;
}
