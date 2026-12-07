import { redirect } from "next/navigation";

import DeleteAccountForm from "@/components/ui/delete-account-form";
import ProfileForm from "@/components/ui/profile-form";
import UsernameForm from "@/components/ui/username-form";
import { currentUser, getMyProfile } from "@/lib/backend";

export const metadata = { title: "Preferences" };

export default async function PreferencesPage() {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }

  const profile = await getMyProfile();

  return (
    <div className="space-y-6">
      <div>
        <h1 className="text-3xl font-black tracking-tight">Preferences</h1>
        <p className="mt-1 text-ink-2 dark:text-paper/60">
          Choose how your account appears to other people.
        </p>
      </div>

      <div className="grid gap-6 lg:grid-cols-3">
        <section className="card flex h-[28rem] flex-col p-5 sm:p-6">
          <h2 className="text-xl font-black tracking-tight">Username</h2>
          <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
            Your public handle appears in your profile address and next to your
            reviews. Signing in still uses your e-mail address.
          </p>

          <UsernameForm key={profile.username} username={profile.username} />
        </section>

        <ProfileForm
          imageUrl={profile.imageUrl ?? ""}
          username={profile.username}
        />

        <section className="card flex h-[28rem] flex-col border border-tomato/30 p-5 sm:p-6">
          <h2 className="text-xl font-black tracking-tight">Delete account</h2>
          <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
            This permanently removes your account and its profile photo from
            ReviewService, along with your lists and watchlist. Your reviews
            stay published under “Deleted user”. This cannot be undone.
          </p>

          <DeleteAccountForm />
        </section>
      </div>
    </div>
  );
}
