import { redirect } from "next/navigation";

import { currentUser } from "@/lib/backend";
import { profilePath } from "@/lib/profile-path";

/**
 * The old profile tab and any bookmark from the id-based URL land on the
 * signed-in account's public profile, which now lives at the username.
 */
export default async function ProfilePage() {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }

  redirect(profilePath(user.name));
}
