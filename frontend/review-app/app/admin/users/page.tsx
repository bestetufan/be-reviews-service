import Link from "next/link";
import { redirect, unstable_rethrow } from "next/navigation";

import AdminUserRow from "@/components/ui/admin-user-row";
import AdminUsersSearch from "@/components/ui/admin-users-search";
import Pagination from "@/components/ui/pagination";
import { currentUser, listUsers } from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";
import type { UserPageModel } from "@/types/models";

export const metadata = { title: "Users" };

type AdminUsersSearchParams = {
  q?: string;
  page?: string;
};

export default async function AdminUsersPage({
  searchParams,
}: {
  searchParams: Promise<AdminUsersSearchParams>;
}) {
  const user = await currentUser();

  if (!user) {
    redirect("/");
  }
  if (!hasAdminRole(user.role)) {
    redirect("/");
  }

  const { q, page } = await searchParams;
  const searchQuery = typeof q === "string" ? q.trim() : "";
  const parsedPage = Number(page);
  const requestedPage =
    Number.isInteger(parsedPage) && parsedPage > 0 ? parsedPage : 1;

  let users: UserPageModel = {
    items: [],
    totalCount: 0,
    page: requestedPage,
    pageSize: 20,
  };
  let failed = false;

  try {
    users = await listUsers(searchQuery || undefined, requestedPage);

    // A stale bookmark can point past the last page after accounts disappear.
    // Re-read the last page instead of rendering an empty slice next to a total.
    const lastPage = Math.max(1, Math.ceil(users.totalCount / users.pageSize));
    if (requestedPage > lastPage && users.totalCount > 0) {
      users = await listUsers(searchQuery || undefined, lastPage);
    }
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not load the user list:", error);
    failed = true;
  }

  const totalPages = Math.max(1, Math.ceil(users.totalCount / users.pageSize));

  return (
    <div className="mx-auto max-w-3xl space-y-6">
      <Link href="/admin" className="btn btn-ghost">
        ← Admin dashboard
      </Link>

      <div>
        <h1 className="text-3xl font-black tracking-tight">People</h1>
        <p className="mt-2 text-ink-2 dark:text-paper/70">
          Every account can write reviews. Only administrators can add items
          and categories, or change the role of somebody else.
        </p>
      </div>

      <AdminUsersSearch value={searchQuery} />

      {failed ? (
        <div className="card px-6 py-6">
          <p className="text-sm font-semibold text-tomato">
            The accounts could not be loaded. Check that the API is running and
            that the database schema is up to date.
          </p>
        </div>
      ) : users.items.length === 0 ? (
        <div className="card px-6 py-6">
          <p className="text-sm text-ink-2 dark:text-paper/70">
            {searchQuery
              ? `No people match “${searchQuery}”.`
              : "There are no accounts yet."}
          </p>
        </div>
      ) : (
        <div className="overflow-hidden rounded-2xl border border-edge dark:border-edge-dark">
          <div className="hidden grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)_auto] gap-3 border-b border-edge bg-paper-2/60 px-4 py-2 text-xs font-bold tracking-wide text-ink-2 uppercase dark:border-edge-dark dark:bg-night-2/60 dark:text-paper/60 sm:grid">
            <span>Person</span>
            <span>E-mail</span>
            <span className="text-right">Role</span>
          </div>

          <ul className="divide-y divide-edge dark:divide-edge-dark">
            {users.items.map((row) => (
              <li key={row.id}>
                <AdminUserRow
                  user={row}
                  isSelf={row.id === user.id}
                  page={users.page}
                  search={searchQuery}
                />
              </li>
            ))}
          </ul>
        </div>
      )}

      {failed ? null : (
        <p className="text-sm text-ink-2 dark:text-paper/60">
          {users.totalCount === 1 ? "1 account" : `${users.totalCount} accounts`}
          {searchQuery ? ` matching “${searchQuery}”` : ""}
        </p>
      )}

      {failed ? null : (
        <Pagination
          basePath="/admin/users"
          query={{ q: searchQuery }}
          pageIndex={users.page}
          totalPages={totalPages}
        />
      )}

      <p className="text-sm text-ink-2 dark:text-paper/60">
        The administrators listed under <code>Admin:Usernames</code> in
        configuration are promoted again on every start of the API.
      </p>
    </div>
  );
}
