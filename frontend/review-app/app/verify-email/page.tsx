"use client";

import Link from "next/link";
import { useActionState, useEffect, useRef, useState } from "react";

import ResendVerificationForm from "@/components/ui/resend-verification-form";
import SubmitButton from "@/components/ui/submit-button";
import { idleFormState } from "@/lib/form-state";
import useRetryCountdown from "@/lib/use-retry-countdown";

import { verifyEmailAction } from "../actions";

/**
 * The token arrives in the query string, so it is copied into the form state and
 * removed from the address bar and the history with `history.replaceState` on
 * mount. From then on only the hidden field carries it. The visitor still has to
 * press the button: a mail client that pre-fetches links must not spend the
 * token before the account owner clicks.
 */
export default function VerifyEmailPage() {
  const [state, formAction] = useActionState(verifyEmailAction, idleFormState);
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
        <span className="chip">Almost in</span>
        <h1 className="mt-4 text-4xl leading-tight font-black tracking-tight">
          One click and you are set.
        </h1>
        <p className="mt-3 text-ink-2 dark:text-paper/70">
          The link works once and expires after a day. Confirming the address is
          what lets your account sign in.
        </p>
      </div>

      <div className="card px-6 py-8">
        <h2 className="text-2xl font-black tracking-tight">Activate your account</h2>

        {token === null ? (
          <p className="mt-4 text-sm text-ink-2 dark:text-paper/60">
            Checking the link...
          </p>
        ) : token === "" ? (
          <div className="mt-4 space-y-4">
            <p
              role="alert"
              className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20"
            >
              This link is missing its token. Request a new activation email.
            </p>
            <ResendVerificationForm />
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
          <>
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

              <SubmitButton
                pendingLabel="Confirming..."
                disabled={retryAfter > 0}
              >
                {retryAfter > 0
                  ? `Try again in ${retryAfter}s`
                  : "Confirm my email address"}
              </SubmitButton>
            </form>

            {state.status === "error" ? (
              <div className="mt-6 space-y-3 border-t border-ink/10 pt-6 dark:border-paper/10">
                <p className="text-sm text-ink-2 dark:text-paper/60">
                  Need a new link? We can send one to the address on the account.
                </p>
                <ResendVerificationForm />
              </div>
            ) : null}
          </>
        )}

        <p className="mt-6 text-center text-sm text-ink-2 dark:text-paper/60">
          Already confirmed?{" "}
          <Link href="/login" className="font-bold text-tomato hover:underline">
            Sign in
          </Link>
        </p>
      </div>
    </div>
  );
}
