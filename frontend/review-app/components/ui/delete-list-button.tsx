"use client";

import { deleteListAction } from "@/app/actions";
import ConfirmSubmitButton from "./confirm-submit-button";

/** The compact delete control on a list card, with the shared confirmation. */
export default function DeleteListButton({
  listId,
  listName,
}: {
  listId: number;
  listName: string;
}) {
  return (
    <form action={deleteListAction}>
      <input type="hidden" name="listId" value={listId} />
      <ConfirmSubmitButton
        confirmation={`Delete the "${listName}" list? Its items are not deleted.`}
        confirmationTitle="Delete list?"
        confirmLabel="Delete list"
        pendingLabel="Deleting…"
        className="rounded-full px-2.5 py-1 text-xs font-bold text-tomato transition hover:bg-tomato/10"
      >
        Delete
      </ConfirmSubmitButton>
    </form>
  );
}
