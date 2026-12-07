"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import { useSession } from "next-auth/react";

import { hasAdminRole } from "@/lib/roles";
import UserMenu from "./user-menu";

// The username menu replaces the old Profile link and Sign out button. Own
// profile navigation now comes from the author links on reviews and lists.
const LINKS = [
  { href: "/", label: "Discover", requiresSession: false, requiresAdmin: false },
  { href: "/lists", label: "My lists", requiresSession: true, requiresAdmin: false },
  { href: "/watchlist", label: "Watchlist", requiresSession: true, requiresAdmin: false },
  { href: "/reviews", label: "My reviews", requiresSession: true, requiresAdmin: false },
  { href: "/admin", label: "Admin", requiresSession: true, requiresAdmin: true },
];

export default function SiteNav({
  imageUrl,
}: {
  imageUrl?: string | null;
}) {
  const pathname = usePathname();
  const { data: session, status } = useSession();
  const links = LINKS.filter(
    (link) =>
      (!link.requiresSession || session) &&
      (!link.requiresAdmin || hasAdminRole(session?.user.role))
  );

  return (
    <div className="ml-auto flex min-w-0 items-center gap-2">
      <nav
        aria-label="Main"
        className="flex min-w-0 items-center gap-1 overflow-x-auto"
      >
        {links.map((link) => {
          const active =
            link.href === "/" ? pathname === "/" : pathname.startsWith(link.href);

          return (
            <Link
              key={link.href}
              href={link.href}
              aria-current={active ? "page" : undefined}
              className={`inline-flex h-9 items-center rounded-full px-2 py-1.5 text-[0.82rem] font-semibold whitespace-nowrap transition sm:px-3 sm:text-sm ${
                link.href === "/" ? "w-[6.5rem] justify-center" : ""
              } ${
                active
                  ? "bg-ink text-paper dark:bg-paper dark:text-ink"
                  : "text-ink-2 hover:bg-paper-2 dark:text-paper/70 dark:hover:bg-night-2"
              }`}
            >
              {link.label}
            </Link>
          );
        })}
      </nav>

      {status === "loading" ? (
        <span className="size-9 animate-pulse rounded-full bg-paper-2 dark:bg-night-2" />
      ) : session ? (
        <UserMenu username={session.user.name} imageUrl={imageUrl} />
      ) : (
        <Link
          href="/login"
          className="inline-flex h-9 w-[6.5rem] items-center justify-center rounded-full bg-tomato px-2 py-1.5 text-[0.82rem] font-semibold whitespace-nowrap text-white transition hover:bg-tomato/90 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-tomato sm:px-3 sm:text-sm"
        >
          Sign in
        </Link>
      )}
    </div>
  );
}
