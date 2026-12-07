"use client";

import Link from "next/link";
import { useSession } from "next-auth/react";

import { hasAdminRole } from "@/lib/roles";

/**
 * The footer duplicates the two catalogue-wide destinations. "Add an item" is
 * administrator-only, so it waits for the session like the nav does; the server
 * still rejects the write whatever the footer shows.
 */
export default function SiteFooter() {
  const { data: session } = useSession();

  return (
    <footer className="mt-16 border-t border-edge/80 py-8 dark:border-edge-dark/80">
      <div className="mx-auto flex w-full max-w-6xl flex-col gap-2 px-4 text-sm text-ink-2 sm:flex-row sm:items-center sm:justify-between sm:px-6 dark:text-paper/60">
        <p>
          BE Reviews — opinions, not adverts. Built with Next.js and a .NET API.
        </p>
        <p className="flex items-center gap-3">
          <Link href="/" className="hover:text-tomato">
            Discover
          </Link>
          <Link href="/credits" className="hover:text-tomato">
            Credits
          </Link>
          {hasAdminRole(session?.user.role) ? (
            <Link href="/admin/items" className="hover:text-tomato">
              Add an item
            </Link>
          ) : null}
        </p>
      </div>
    </footer>
  );
}
