"use client";

import { useRouter } from "next/navigation";
import { useSession } from "next-auth/react";
import { useActionState } from "react";

import { changeUsernameAction } from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import {
  USERNAME_COOLDOWN_DAYS,
  USERNAME_MAX_LENGTH,
  USERNAME_MIN_LENGTH,
  USERNAME_PATTERN,
} from "@/lib/username-policy";
import SubmitButton from "./submit-button";

/**
 * The public handle is separate from sign-in: it can change once every 30 days
 * while the e-mail address stays the same. The API validates the value; this
 * form only shows the message and refreshes the session so the nav and profile
 * links follow the new name immediately.
 */
export default function UsernameForm({ username }: { username: string }) {
  const router = useRouter();
  const { update } = useSession();
  const [state, formAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await changeUsernameAction(previous, formData);

      if (next.status === "success") {
        const value = formData.get("username");
        if (typeof value === "string" && value.trim()) {
          await update({ name: value.trim() });
        }
        router.refresh();
      }

      return next;
    },
    idleFormState
  );

  return (
    <form action={formAction} className="mt-6 space-y-3">
      <div>
        <label htmlFor="username" className="label">
          Username
        </label>
        <input
          id="username"
          name="username"
          type="text"
          required
          minLength={USERNAME_MIN_LENGTH}
          maxLength={USERNAME_MAX_LENGTH}
          pattern={USERNAME_PATTERN}
          title={`Start with a letter, then use letters, digits or underscores (${USERNAME_MIN_LENGTH}–${USERNAME_MAX_LENGTH} characters).`}
          defaultValue={username}
          autoComplete="username"
          className="input"
        />
        <p className="mt-1.5 text-xs text-ink-2 dark:text-paper/60">
          {USERNAME_MIN_LENGTH}–{USERNAME_MAX_LENGTH} characters, starts with a
          letter, then letters, digits or underscores. You can change it once
          every {USERNAME_COOLDOWN_DAYS} days.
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

      <SubmitButton pendingLabel="Saving…" className="btn btn-primary">
        Save username
      </SubmitButton>
    </form>
  );
}
