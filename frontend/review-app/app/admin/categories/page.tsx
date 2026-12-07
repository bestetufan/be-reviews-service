import Link from "next/link";
import { redirect, unstable_rethrow } from "next/navigation";

import AdminCategoryCrudForm from "@/components/ui/admin-category-crud-form";
import { backend, currentUser } from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";
import type { CategoryModel } from "@/types/models";

export const metadata = { title: "Manage categories" };

export default async function AdminCategoriesPage() {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }
  if (!hasAdminRole(user.role)) {
    redirect("/");
  }

  let categories: CategoryModel[];
  try {
    categories = await backend<CategoryModel[]>("/categories");
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not load categories for management:", error);
    return (
      <div className="mx-auto max-w-2xl space-y-6">
        <Link href="/admin" className="btn btn-ghost">
          ← Admin dashboard
        </Link>
        <div className="card p-6">
          <p role="alert" className="font-semibold text-tomato">
            Categories could not be loaded. Check that the API is running and
            your administrator access is valid.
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
      <AdminCategoryCrudForm categories={categories} />
    </div>
  );
}
