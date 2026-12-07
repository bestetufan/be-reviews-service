"use client";

import Link from "next/link";
import { useActionState } from "react";

import SubmitButton from "@/components/ui/submit-button";
import { idleFormState } from "@/lib/form-state";
import useRetryCountdown from "@/lib/use-retry-countdown";

import { requestPasswordResetAction } from "../actions";

export default function ForgotPasswordPage() {
  const [state, formAction] = useActionState(
    requestPasswordResetAction,
    idleFormState
  );
  const retryAfter = useRetryCountdown(state);

  return (
    <div className="mx-auto grid max-w-4xl gap-8 py-6 md:grid-cols-2 md:items-center">
      <div className="hidden md:block">
        <span className="chip">Locked out</span>
        <h1 className="mt-4 text-4xl leading-tight font-black tracking-tight">
          It happens to everyone.
        </h1>
        <p className="mt-3 text-ink-2 dark:text-paper/70">
          Enter the address you signed up with and we will send a link that lets
          you choose a new password. The link is valid once and expires after a
          short while.
        </p>
      </div>

      <div className="card px-6 py-8">
        <h2 className="text-2xl font-black tracking-tight">Reset your password</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
          We will not say whether the address has an account.
        </p>

        <form action={formAction} className="mt-6 space-y-4">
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

          <div>
            <label htmlFor="email" className="label">
              Email
            </label>
            <input
              id="email"
              name="email"
              type="email"
              required
              maxLength={320}
              autoComplete="email"
              className="input"
            />
          </div>

          <SubmitButton
            pendingLabel="Sending…"
            disabled={retryAfter > 0}
          >
            {retryAfter > 0
              ? `Try again in ${retryAfter}s`
              : "Send reset link"}
          </SubmitButton>
        </form>

        <p className="mt-6 text-center text-sm text-ink-2 dark:text-paper/60">
          Remembered it?{" "}
          <Link href="/login" className="font-bold text-tomato hover:underline">
            Sign in
          </Link>
        </p>
      </div>
    </div>
  );
}
