import Link from "next/link";
import { notFound, redirect, unstable_rethrow } from "next/navigation";

import AdminItemCrudForm from "@/components/ui/admin-item-crud-form";
import {
  ApiError,
  backend,
  currentUser,
  getItem,
  listGenres,
  listImageSearchCategories,
} from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";
import type { CategoryModel, GenreModel, ItemModel } from "@/types/models";

export const metadata = { title: "Edit item" };

export default async function EditItemPage({
  params,
}: {
  params: Promise<{ id: string }>;
}) {
  const user = await currentUser();
  if (!user) {
    redirect("/login");
  }
  if (!hasAdminRole(user.role)) {
    redirect("/");
  }

  const { id } = await params;
  const itemId = Number(id);
  if (!Number.isInteger(itemId) || itemId <= 0) {
    notFound();
  }

  let item: ItemModel;
  let categories: CategoryModel[];
  let genres: GenreModel[];
  let imageSearchCategories: string[];
  try {
    // Only the edited item is read: the picker searches the catalogue when the
    // administrator asks for another one, so the page never loads it whole.
    [item, categories, genres, imageSearchCategories] = await Promise.all([
      getItem(itemId),
      backend<CategoryModel[]>("/categories"),
      listGenres(),
      listImageSearchCategories(),
    ]);
  } catch (error) {
    unstable_rethrow(error);
    if (error instanceof ApiError && error.status === 404) {
      notFound();
    }
    console.error("Could not load catalogue data for item management:", error);
    return (
      <div className="mx-auto max-w-2xl space-y-6">
        <Link href="/admin/items" className="btn btn-ghost">
          ← Manage items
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
        <Link href={`/items/${item.id}`} className="btn btn-ghost">
          ← Back to the item
        </Link>
        <Link href="/" className="btn btn-ghost">
          Browse the catalogue
        </Link>
      </div>
      <AdminItemCrudForm
        initialItem={item}
        categories={categories}
        genreOptions={genres}
        imageSearchCategories={imageSearchCategories}
      />
    </div>
  );
}
