"use client";

import { useState } from "react";

import EmptyState from "@/components/ui/empty-state";
import ListManager from "@/components/ui/list-manager";
import UserListCard from "@/components/ui/user-list-card";
import type { UserListModel } from "@/types/models";

/**
 * The lists page starts as a plain shelf: the create/rename/delete form stays
 * hidden until the owner asks for it, and closes itself again as soon as an
 * action succeeds, so the refreshed lists are what the user sees next.
 */
export default function ListWorkspace({
  lists,
  username,
}: {
  lists: UserListModel[];
  username: string;
}) {
  const [managing, setManaging] = useState(false);

  return (
    <div className="space-y-6">
      <div className="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 className="text-3xl font-black tracking-tight">Your lists</h1>
          <p className="mt-1 text-ink-2 dark:text-paper/60">
            Build shelves of your own. Other people see them on your profile.
          </p>
        </div>
        <button
          type="button"
          onClick={() => setManaging((current) => !current)}
          aria-expanded={managing}
          aria-controls="list-form"
          className="btn btn-ghost"
        >
          {managing ? "Close" : "Manage your lists"}
        </button>
      </div>

      {managing ? (
        <ListManager lists={lists} onSuccess={() => setManaging(false)} />
      ) : null}

      {lists.length === 0 ? (
        <EmptyState
          emoji="🗂️"
          title="No lists yet"
          description="Open “Manage your lists”, name a shelf, then add items to it from their pages."
          action={
            managing ? undefined : (
              <button
                type="button"
                onClick={() => setManaging(true)}
                className="btn btn-primary"
              >
                Create a list
              </button>
            )
          }
        />
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2 lg:grid-cols-3">
          {lists.map((list) => (
            <li key={list.id}>
              <UserListCard list={list} owner={username} canManage />
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
