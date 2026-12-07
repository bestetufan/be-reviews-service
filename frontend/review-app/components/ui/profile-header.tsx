import UserAvatar from "./user-avatar";

/**
 * The public profile header. The photo is read-only here; changing it is a
 * preference, so the photo form lives on /preferences instead of turning the
 * profile itself into an upload screen.
 */
export default function ProfileHeader({
  username,
  imageUrl,
  joined,
}: {
  username: string;
  imageUrl?: string | null;
  joined?: string | null;
}) {
  return (
    <header className="card p-5 sm:p-6">
      <div className="flex flex-wrap items-center gap-4">
        <UserAvatar
          imageUrl={imageUrl}
          username={username}
          size="profile"
          alt={`${username}'s profile`}
        />

        <div className="min-w-0">
          <h1 className="truncate text-3xl font-black tracking-tight">
            {username}
          </h1>
          {joined ? (
            <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
              Member since {joined}
            </p>
          ) : null}
        </div>
      </div>
    </header>
  );
}
