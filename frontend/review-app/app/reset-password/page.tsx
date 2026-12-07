"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";

import SubmitButton from "@/components/ui/submit-button";
import { idleFormState } from "@/lib/form-state";
import {
  PASSWORD_MAX_LENGTH,
  PASSWORD_MIN_LENGTH,
} from "@/lib/password-policy";
import useRetryCountdown from "@/lib/use-retry-countdown";

import { resetPasswordAction } from "../actions";

/**
 * The token arrives in the query string, so it is copied into the form state and
 * removed from the address bar and the history with `history.replaceState` on
 * mount. From then on only the hidden field carries it.
 */
export default function ResetPasswordPage() {
  const [state, formAction] = useActionState(
    resetPasswordAction,
    idleFormState
  );
  const [token, setToken] = useState<string | null>(null);
  const tokenCaptured = useRef(false);
  const retryAfter = useRetryCountdown(state);

  useEffect(() => {
    // React Strict Mode runs mount effects twice in development. The first run
    // removes the token from the address bar, so a second run would read an
    // empty query string and report a missing token.
    if (tokenCaptured.current) {
      return;
    }
    tokenCaptured.current = true;

    const value = new URLSearchParams(window.location.search).get("token") ?? "";
    setToken(value);

    if (value) {
      window.history.replaceState(null, "", window.location.pathname);
    }
  }, []);

  return (
    <div className="mx-auto grid max-w-4xl gap-8 py-6 md:grid-cols-2 md:items-center">
      <div className="hidden md:block">
        <span className="chip">Almost back in</span>
        <h1 className="mt-4 text-4xl leading-tight font-black tracking-tight">
          Choose a new password.
        </h1>
        <p className="mt-3 text-ink-2 dark:text-paper/70">
          The link works once. Every device that was signed in with the old
          password is signed out as soon as you set the new one.
        </p>
      </div>

      <div className="card px-6 py-8">
        <h2 className="text-2xl font-black tracking-tight">New password</h2>

        {token === null ? (
          <p className="mt-4 text-sm text-ink-2 dark:text-paper/60">
            Checking the link…
          </p>
        ) : token === "" ? (
          <div className="mt-4 space-y-4">
            <p
              role="alert"
              className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20"
            >
              This link is missing its token. Request a new reset link.
            </p>
            <Link
              href="/forgot-password"
              className="font-bold text-tomato hover:underline"
            >
              Send a new reset link
            </Link>
          </div>
        ) : state.status === "success" ? (
          <div className="mt-4 space-y-4">
            <p
              role="status"
              className="rounded-2xl bg-honey-2 px-3 py-2 text-sm font-semibold text-ink"
            >
              {state.message}
            </p>
            <Link
              href="/login"
              className="font-bold text-tomato hover:underline"
            >
              Go to the sign-in form
            </Link>
          </div>
        ) : (
          <form action={formAction} className="mt-6 space-y-4">
            {state.status === "error" ? (
              <p
                role="alert"
                className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20"
              >
                {state.message}
              </p>
            ) : null}

            <input type="hidden" name="token" value={token} />

            <div>
              <label htmlFor="newPassword" className="label">
                New password
              </label>
              <input
                id="newPassword"
                name="newPassword"
                type="password"
                required
                minLength={PASSWORD_MIN_LENGTH}
                maxLength={PASSWORD_MAX_LENGTH}
                autoComplete="new-password"
                className="input"
              />
              <p className="mt-1.5 text-xs text-ink-2/70 dark:text-paper/50">
                {PASSWORD_MIN_LENGTH}–{PASSWORD_MAX_LENGTH} characters.
              </p>
            </div>

            <div>
              <label htmlFor="confirmPassword" className="label">
                Confirm new password
              </label>
              <input
                id="confirmPassword"
                name="confirmPassword"
                type="password"
                required
                minLength={PASSWORD_MIN_LENGTH}
                maxLength={PASSWORD_MAX_LENGTH}
                autoComplete="new-password"
                className="input"
              />
            </div>

            <SubmitButton
              pendingLabel="Saving…"
              disabled={retryAfter > 0}
            >
              {retryAfter > 0
                ? `Try again in ${retryAfter}s`
                : "Set new password"}
            </SubmitButton>
          </form>
        )}

        <p className="mt-6 text-center text-sm text-ink-2 dark:text-paper/60">
          Link expired?{" "}
          <Link
            href="/forgot-password"
            className="font-bold text-tomato hover:underline"
          >
            Request another one
          </Link>
        </p>
      </div>
    </div>
  );
}
