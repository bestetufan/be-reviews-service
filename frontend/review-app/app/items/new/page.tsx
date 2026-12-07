import { redirect } from "next/navigation";

import { currentUser } from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";

export const metadata = { title: "Add an item" };

export default async function NewItemPage() {
  const user = await currentUser();
  if (!user) {
    redirect("/login");
  }
  if (!hasAdminRole(user.role)) {
    redirect("/");
  }

  redirect("/admin/items");
}
