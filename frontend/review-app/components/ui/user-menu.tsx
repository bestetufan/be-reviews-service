"use client";

import Link from "next/link";
import { signOut } from "next-auth/react";
import { useEffect, useRef, useState } from "react";

import UserAvatar from "./user-avatar";

/**
 * The account menu that replaces the old Profile link and Sign out button.
 * Preferences is where a signed-in user changes their profile photo.
 */
export default function UserMenu({
  username,
  imageUrl,
}: {
  username: string;
  imageUrl?: string | null;
}) {
  const [open, setOpen] = useState(false);
  const menuRef = useRef<HTMLDivElement>(null);
  const buttonRef = useRef<HTMLButtonElement>(null);

  useEffect(() => {
    if (!open) {
      return;
    }

    function handlePointerDown(event: PointerEvent) {
      if (!menuRef.current?.contains(event.target as Node)) {
        setOpen(false);
      }
    }

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") {
        setOpen(false);
        buttonRef.current?.focus();
      }
    }

    document.addEventListener("pointerdown", handlePointerDown);
    document.addEventListener("keydown", handleKeyDown);

    return () => {
      document.removeEventListener("pointerdown", handlePointerDown);
      document.removeEventListener("keydown", handleKeyDown);
    };
  }, [open]);

  return (
    <div ref={menuRef} className="relative">
      <button
        ref={buttonRef}
        type="button"
        onClick={() => setOpen((current) => !current)}
        aria-expanded={open}
        aria-haspopup="menu"
        aria-controls="user-menu"
        aria-label={`Account menu for ${username}`}
        className="inline-flex h-9 max-w-[10rem] items-center gap-2 rounded-full border border-edge px-2 py-1.5 text-[0.82rem] font-semibold text-ink-2 transition hover:border-ink/25 hover:text-ink sm:px-2.5 sm:text-sm dark:border-edge-dark dark:text-paper/70 dark:hover:text-paper"
      >
        <UserAvatar
          username={username}
          imageUrl={imageUrl}
          size="menu"
          alt={`${username}'s profile`}
        />
        <span className="truncate">{username}</span>
        <span
          aria-hidden="true"
          className={`text-[0.65rem] transition-transform ${open ? "rotate-180" : ""}`}
        >
          ▼
        </span>
      </button>

      {open ? (
        <div
          id="user-menu"
          role="menu"
          className="absolute right-0 z-50 mt-2 w-44 overflow-hidden rounded-2xl border border-edge bg-paper p-1 shadow-lg dark:border-edge-dark dark:bg-night"
        >
          <Link
            href="/preferences"
            role="menuitem"
            onClick={() => setOpen(false)}
            className="block rounded-xl px-3 py-2 text-sm font-semibold text-ink-2 transition hover:bg-paper-2 hover:text-ink dark:text-paper/70 dark:hover:bg-night-2 dark:hover:text-paper"
          >
            Preferences
          </Link>
          <button
            type="button"
            role="menuitem"
            onClick={() => {
              setOpen(false);
              void signOut({ callbackUrl: "/" });
            }}
            className="block w-full rounded-xl px-3 py-2 text-left text-sm font-semibold text-ink-2 transition hover:bg-paper-2 hover:text-ink dark:text-paper/70 dark:hover:bg-night-2 dark:hover:text-paper"
          >
            Sign out
          </button>
        </div>
      ) : null}
    </div>
  );
}
