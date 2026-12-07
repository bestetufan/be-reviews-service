"use client";

import { usePathname, useRouter } from "next/navigation";
import { useSession } from "next-auth/react";
import { useEffect } from "react";

const PROTECTED_PREFIXES = [
  "/profile",
  "/preferences",
  "/watchlist",
  "/reviews",
  "/admin",
];

function isProtected(pathname: string): boolean {
  return PROTECTED_PREFIXES.some(
    (prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`)
  );
}

/**
 * NextAuth keeps every tab in sync through the session cookie, but an already
 * rendered protected screen is not re-fetched by that event. When a sign-out in
 * another tab turns the session off, this sends the current tab home instead of
 * leaving the old page on screen.
 */
export default function SessionGuard() {
  const { status } = useSession();
  const pathname = usePathname();
  const router = useRouter();

  useEffect(() => {
    if (status === "unauthenticated" && isProtected(pathname)) {
      router.replace("/");
    }
  }, [status, pathname, router]);

  return null;
}
