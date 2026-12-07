"use client";

import { useActionState } from "react";

import SubmitButton from "@/components/ui/submit-button";
import { idleFormState } from "@/lib/form-state";
import useRetryCountdown from "@/lib/use-retry-countdown";

import { resendVerificationAction } from "@/app/actions";

/**
 * Asks for another activation link. The email field is hidden when the caller
 * already knows the address (the registration screen and the failed-link
 * screen), and shown on its own when the visitor arrives without a token.
 */
export default function ResendVerificationForm({
  email,
}: {
  email?: string;
}) {
  const [state, formAction] = useActionState(
    resendVerificationAction,
    idleFormState
  );
  const retryAfter = useRetryCountdown(state);

  return (
    <form action={formAction} className="space-y-3">
      {state.status === "error" ? (
        <p
          role="alert"
          className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20"
        >
          {state.message}
        </p>
      ) : null}

      {state.status === "success" ? (
        <p
          role="status"
          className="rounded-2xl bg-honey-2 px-3 py-2 text-sm font-semibold text-ink"
        >
          {state.message}
        </p>
      ) : null}

      {email ? (
        <input type="hidden" name="email" value={email} />
      ) : (
        <div>
          <label htmlFor="resend-email" className="label">
            Email
          </label>
          <input
            id="resend-email"
            name="email"
            type="email"
            required
            maxLength={320}
            autoComplete="email"
            className="input"
          />
        </div>
      )}

      <SubmitButton pendingLabel="Sending..." disabled={retryAfter > 0}>
        {retryAfter > 0
          ? `Try again in ${retryAfter}s`
          : "Send a new activation link"}
      </SubmitButton>
    </form>
  );
}
