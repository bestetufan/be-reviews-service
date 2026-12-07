"use client";

import { useRouter } from "next/navigation";
import { useActionState, useState } from "react";

import { deleteUserAction, updateUserRoleAction } from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import type { UserModel } from "@/types/models";
import ConfirmSubmitButton from "./confirm-submit-button";
import SubmitButton from "./submit-button";

/**
 * One compact account row. An administrator cannot change or delete their own
 * account: the API refuses it, and hiding the controls here says so before the
 * round trip. The save button only wakes up once the picker differs from the
 * stored role, so an unchanged row cannot send a pointless request.
 */
export default function AdminUserRow({
  user,
  isSelf,
  page = 1,
  search = "",
}: {
  user: UserModel;
  isSelf: boolean;
  page?: number;
  search?: string;
}) {
  const router = useRouter();
  const [roleSelection, setRoleSelection] = useState({
    sourceRole: user.role,
    role: user.role,
    savedRole: user.role,
  });
  if (roleSelection.sourceRole !== user.role) {
    setRoleSelection({
      sourceRole: user.role,
      role: user.role,
      savedRole: user.role,
    });
  }
  const { role, savedRole } = roleSelection;
  const [roleResultDismissed, setRoleResultDismissed] = useState(false);
  const [roleState, roleFormAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await updateUserRoleAction(previous, formData);
      setRoleResultDismissed(false);

      if (next.status === "success") {
        const submittedRole = formData.get("role");
        if (submittedRole === "Admin" || submittedRole === "User") {
          setRoleSelection((current) => ({
            ...current,
            role: submittedRole,
            savedRole: submittedRole,
          }));
        }
        router.refresh();
      }

      return next;
    },
    idleFormState
  );
  const [deleteState, deleteFormAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await deleteUserAction(previous, formData);

      if (next.status === "success") {
        router.refresh();
      }

      return next;
    },
    idleFormState
  );

  const error =
    roleState.status === "error" && !roleResultDismissed
      ? roleState.message
      : deleteState.status === "error"
        ? deleteState.message
        : undefined;

  return (
    <div className="grid gap-3 px-4 py-3 sm:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)_auto] sm:items-center">
      <div className="min-w-0">
        <p className="flex items-center gap-2 truncate font-bold">
          {user.username}
          {isSelf ? <span className="chip">you</span> : null}
        </p>
        <p className="truncate text-xs text-ink-2 dark:text-paper/60 sm:hidden">
          {user.email}
        </p>
      </div>

      <p className="hidden truncate text-sm text-ink-2 dark:text-paper/60 sm:block">
        {user.email}
      </p>

      <div className="flex flex-wrap items-center justify-end gap-2">
        <form
          action={roleFormAction}
          onReset={(event) => event.preventDefault()}
          className="flex items-center gap-2"
        >
          <input type="hidden" name="userId" value={user.id} />

          <label htmlFor={`role-${user.id}`} className="sr-only">
            Role for {user.username}
          </label>
          <select
            id={`role-${user.id}`}
            name="role"
            value={role}
            onChange={(event) => {
              const nextRole = event.target.value;
              if (nextRole === "Admin" || nextRole === "User") {
                setRoleSelection((current) => ({
                  ...current,
                  role: nextRole,
                }));
              }
              setRoleResultDismissed(true);
            }}
            disabled={isSelf}
            className="input w-auto py-1.5 text-sm"
          >
            <option value="User">User</option>
            <option value="Admin">Admin</option>
          </select>

          {isSelf ? null : (
            <SubmitButton
              pendingLabel="Saving…"
              disabled={role === savedRole}
              className="btn btn-ghost px-4 py-1.5 text-xs"
            >
              Save
            </SubmitButton>
          )}
        </form>

        {isSelf ? null : (
          <form action={deleteFormAction}>
            <input type="hidden" name="userId" value={user.id} />
            <input type="hidden" name="page" value={page} />
            <input type="hidden" name="q" value={search} />

            <ConfirmSubmitButton
              destructive
              confirmationTitle={`Delete ${user.username}?`}
              confirmation={`Delete ${user.username} (${user.email})? This cannot be undone. Their reviews stay published under “Deleted user”.`}
              confirmLabel="Delete account"
              pendingLabel="Deleting…"
              className="btn btn-ghost px-3 py-1.5 text-xs"
            >
              Delete
            </ConfirmSubmitButton>
          </form>
        )}
      </div>

      {error ? (
        <p
          role="alert"
          className="text-sm font-semibold text-tomato dark:text-tomato sm:col-span-3"
        >
          {error}
        </p>
      ) : null}

      {roleState.status === "success" && !roleResultDismissed ? (
        <p
          role="status"
          className="text-sm font-semibold text-teal dark:text-teal-lite sm:col-span-3"
        >
          {roleState.message}
        </p>
      ) : null}
    </div>
  );
}
