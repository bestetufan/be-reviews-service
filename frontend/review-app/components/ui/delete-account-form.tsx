"use client";

import { signOut } from "next-auth/react";
import { useActionState, useEffect } from "react";

import { deleteAccountAction } from "@/app/actions";
import { idleFormState } from "@/lib/form-state";
import ConfirmSubmitButton from "./confirm-submit-button";

/**
 * Removing the account needs the current password and one explicit confirmation
 * in the app's dialog. Reviews are kept, so the warning names the label their
 * authors will show after the account is gone. On success the session is closed
 * and the visitor lands on the home page.
 */
export default function DeleteAccountForm() {
  const [state, formAction] = useActionState(deleteAccountAction, idleFormState);

  useEffect(() => {
    if (state.status === "success") {
      void signOut({ callbackUrl: "/" });
    }
  }, [state.status]);

  return (
    <form action={formAction} className="mt-6 space-y-3">
      <div>
        <label htmlFor="delete-account-password" className="label">
          Password
        </label>
        <input
          id="delete-account-password"
          name="password"
          type="password"
          required
          autoComplete="current-password"
          className="input"
        />
        <p className="mt-1.5 text-xs text-ink-2 dark:text-paper/60">
          Confirm the password of this account before deleting it.
        </p>
      </div>

      {state.status === "error" ? (
        <p role="alert" className="text-sm font-semibold text-tomato">
          {state.message}
        </p>
      ) : null}

      {state.status === "success" ? (
        <p className="text-sm font-semibold text-teal dark:text-teal-lite">
          {state.message}
        </p>
      ) : null}

      <ConfirmSubmitButton
        destructive
        confirmationTitle="Delete your account?"
        confirmation="This cannot be undone. Your reviews stay published under “Deleted user”."
        confirmLabel="Delete my account"
        pendingLabel="Deleting…"
        className="btn btn-ghost"
      >
        Delete account
      </ConfirmSubmitButton>
    </form>
  );
}
