import Link from "next/link";
import { redirect, unstable_rethrow } from "next/navigation";

import AdminItemCrudForm from "@/components/ui/admin-item-crud-form";
import {
  backend,
  currentUser,
  listGenres,
  listImageSearchCategories,
} from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";
import type { CategoryModel, GenreModel } from "@/types/models";

export const metadata = { title: "Manage items" };

export default async function AdminItemsPage() {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }
  if (!hasAdminRole(user.role)) {
    redirect("/");
  }

  let categories: CategoryModel[];
  let genres: GenreModel[];
  let imageSearchCategories: string[];
  try {
    [categories, genres, imageSearchCategories] = await Promise.all([
      backend<CategoryModel[]>("/categories"),
      listGenres(),
      listImageSearchCategories(),
    ]);
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not load catalogue data for item management:", error);
    return (
      <div className="mx-auto max-w-2xl space-y-6">
        <Link href="/admin" className="btn btn-ghost">
          ← Admin dashboard
        </Link>
        <div className="card p-6">
          <p role="alert" className="font-semibold text-tomato">
            Item management data could not be loaded. Check that the API is
            running and your administrator access is valid.
          </p>
        </div>
      </div>
    );
  }

  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <div className="flex flex-wrap items-center gap-2">
        <Link href="/admin" className="btn btn-ghost">
          ← Admin dashboard
        </Link>
        <Link href="/" className="btn btn-ghost">
          Browse the catalogue
        </Link>
      </div>
      <AdminItemCrudForm
        categories={categories}
        genreOptions={genres}
        imageSearchCategories={imageSearchCategories}
      />
    </div>
  );
}
