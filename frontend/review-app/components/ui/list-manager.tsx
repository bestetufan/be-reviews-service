"use client";

import { useActionState, useState } from "react";

import { manageListAction } from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import type { UserListModel } from "@/types/models";
import CrudActionButton from "./crud-action-button";

/**
 * One form for the whole lifecycle of a list, following the admin category
 * form: select a list to rename or delete it, or leave the selection empty to
 * create a new one.
 */
export default function ListManager({
  lists,
  onSuccess,
}: {
  lists: UserListModel[];
  onSuccess?: () => void;
}) {
  const [selectedId, setSelectedId] = useState("");
  const [state, formAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await manageListAction(previous, formData);

      if (next.status === "success") {
        setSelectedId("");
        onSuccess?.();
      }

      return next;
    },
    idleFormState
  );
  const selectedList = lists.find((list) => String(list.id) === selectedId);

  return (
    <section id="list-form" className="card scroll-mt-24 p-5 sm:p-6">
      <div>
        <span className="text-xs font-bold tracking-[0.14em] text-tomato uppercase">
          Collections
        </span>
        <h2 className="mt-2 text-2xl font-black">Create or edit a list</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/70">
          Favorites, everything you watched in a year, or any shelf of your own.
        </p>
      </div>

      <div className="mt-5">
        <label htmlFor="selected-list" className="label">
          Existing list <span className="font-normal">(optional)</span>
        </label>
        <select
          id="selected-list"
          value={selectedId}
          onChange={(event) => setSelectedId(event.target.value)}
          className="input"
        >
          <option value="">Create a new list</option>
          {lists.map((list) => (
            <option key={list.id} value={list.id}>
              {list.name}
            </option>
          ))}
        </select>
      </div>

      <form key={selectedId || "new"} action={formAction} className="mt-4 space-y-4">
        {selectedList ? (
          <input type="hidden" name="listId" value={selectedList.id} />
        ) : null}

        <div>
          <label htmlFor="list-name" className="label">
            Name
          </label>
          <input
            id="list-name"
            name="name"
            required
            maxLength={100}
            defaultValue={selectedList?.name ?? ""}
            placeholder="Favorites"
            className="input"
          />
        </div>

        {state.status === "error" ? (
          <p role="alert" className="text-sm font-semibold text-tomato">
            {state.message}
          </p>
        ) : null}
        {state.status === "success" ? (
          <p
            role="status"
            className="text-sm font-semibold text-teal dark:text-teal-lite"
          >
            {state.message}
          </p>
        ) : null}

        <div className="flex flex-wrap gap-2 border-t border-edge pt-4 dark:border-edge-dark">
          <CrudActionButton
            intent="create"
            label="Create list"
            pendingLabel="Creating…"
            className="btn btn-primary"
          />
          <CrudActionButton
            intent="update"
            label="Rename list"
            pendingLabel="Saving…"
            disabled={!selectedList}
          />
          <CrudActionButton
            intent="delete"
            label="Delete list"
            pendingLabel="Deleting…"
            destructive
            disabled={!selectedList}
            confirmation={
              selectedList
                ? `Delete the "${selectedList.name}" list? Its items are not deleted.`
                : undefined
            }
          />
        </div>
        <p className="text-sm text-ink-2 dark:text-paper/60">
          Deleting a list removes the list and its entries, never the items
          themselves.
        </p>
      </form>
    </section>
  );
}
