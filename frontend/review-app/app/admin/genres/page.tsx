import Link from "next/link";
import { redirect, unstable_rethrow } from "next/navigation";

import AdminGenreCrudForm from "@/components/ui/admin-genre-crud-form";
import { backend, currentUser } from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";
import type { GenreManagementModel } from "@/types/models";

export const metadata = { title: "Manage genres" };

export default async function AdminGenresPage() {
  const user = await currentUser();
  if (!user || !hasAdminRole(user.role)) {
    redirect("/");
  }

  let genres: GenreManagementModel[];
  try {
    genres = await backend<GenreManagementModel[]>("/genres/manage");
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not load genres for management:", error);
    return (
      <div className="mx-auto max-w-2xl space-y-6">
        <Link href="/admin" className="btn btn-ghost">
          ← Admin dashboard
        </Link>
        <div className="card p-6">
          <p role="alert" className="font-semibold text-tomato">
            Genres could not be loaded. Check that the API is running and your
            administrator access is valid.
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <Link href="/admin" className="btn btn-ghost">
        ← Admin dashboard
      </Link>
      <AdminGenreCrudForm genres={genres} />
    </div>
  );
}
