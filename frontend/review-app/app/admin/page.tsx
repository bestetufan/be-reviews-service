import Link from "next/link";
import { redirect } from "next/navigation";

import { currentUser } from "@/lib/backend";
import { hasAdminRole } from "@/lib/roles";

export const metadata = { title: "Admin" };

const SECTIONS = [
  {
    href: "/admin/items",
    title: "Items",
    description: "Create items, or select one to update or delete it.",
    action: "Manage items",
  },
  {
    href: "/admin/categories",
    title: "Categories",
    description: "Create categories, update their names, or remove empty ones.",
    action: "Manage categories",
  },
  {
    href: "/admin/genres",
    title: "Genres",
    description: "Create genres, rename them, or remove unused ones.",
    action: "Manage genres",
  },
  {
    href: "/admin/users",
    title: "People",
    description: "Review registered accounts and change other users' roles.",
    action: "Manage people",
  },
];

export default async function AdminPage() {
  const user = await currentUser();
  if (!user) {
    redirect("/");
  }
  if (!hasAdminRole(user.role)) {
    redirect("/");
  }

  return (
    <div className="mx-auto max-w-5xl space-y-8">
      <div className="space-y-2">
        <span className="chip">Administration</span>
        <h1 className="text-3xl font-black tracking-tight sm:text-4xl">
          Admin panel
        </h1>
        <p className="max-w-2xl text-ink-2 dark:text-paper/70">
          Manage the catalogue and user access. Choose an area to get started.
        </p>
      </div>

      <div className="grid gap-4 md:grid-cols-2 lg:grid-cols-4">
        {SECTIONS.map((section) => (
          <section key={section.href} className="card flex flex-col p-6">
            <h2 className="text-xl font-black">{section.title}</h2>
            <p className="mt-2 flex-1 text-sm leading-6 text-ink-2 dark:text-paper/70">
              {section.description}
            </p>
            <Link href={section.href} className="btn btn-ghost mt-5 w-full">
              {section.action} →
            </Link>
          </section>
        ))}
      </div>

      <Link href="/" className="btn btn-ghost">
        View public catalogue
      </Link>
    </div>
  );
}
