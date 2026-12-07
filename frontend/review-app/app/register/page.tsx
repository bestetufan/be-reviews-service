"use client";

import Link from "next/link";
import { type FormEvent, useState } from "react";

import ResendVerificationForm from "@/components/ui/resend-verification-form";
import { suggestEmailDomain } from "@/lib/email-domain-suggestion";
import { errorState, type FormState } from "@/lib/form-state";
import {
  PASSWORD_MAX_LENGTH,
  PASSWORD_MIN_LENGTH,
} from "@/lib/password-policy";
import useRetryCountdown from "@/lib/use-retry-countdown";
import { register } from "../actions";

export default function RegisterPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");
  const [result, setResult] = useState<FormState | null>(null);
  const [pending, setPending] = useState(false);
  const [registered, setRegistered] = useState(false);
  const retryAfter = useRetryCountdown(result);
  const emailSuggestion = suggestEmailDomain(email);

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setResult(null);

    if (password !== confirmPassword) {
      setResult(errorState("The two passwords do not match."));
      return;
    }

    setPending(true);

    try {
      const outcome = await register({ password, email });
      setResult(outcome);

      if (outcome.status === "success") {
        setRegistered(true);
      }
    } catch (caught) {
      setResult(errorState((caught as Error).message));
    } finally {
      setPending(false);
    }
  };

  return (
    <div className="mx-auto grid max-w-4xl gap-8 py-6 md:grid-cols-2 md:items-center">
      <div className="hidden md:block">
        <span className="chip">Join in</span>
        <h1 className="mt-4 text-4xl leading-tight font-black tracking-tight">
          Everyone has one good review in them.
        </h1>
        <p className="mt-3 text-ink-2 dark:text-paper/70">
          Create an account, save what you want to try next, and tell people
          whether it was worth it.
        </p>
      </div>

      <div className="card px-6 py-8">
        <h2 className="text-2xl font-black tracking-tight">Create an account</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
          It takes less than a minute.
        </p>

        {registered ? (
          <div className="mt-6 space-y-4">
            <p
              role="status"
              className="rounded-2xl bg-honey-2 px-3 py-2 text-sm font-semibold text-ink"
            >
              Account created. We sent an activation link to {email}; open it
              before signing in.
            </p>
            <p className="text-sm text-ink-2 dark:text-paper/60">
              Did not get it? Send another one.
            </p>
            <ResendVerificationForm email={email} />
          </div>
        ) : (
        <form onSubmit={handleSubmit} method="POST" className="mt-6 space-y-4">
          {result?.status === "error" ? (
            <p role="alert" className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20">
              {result.message}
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
              value={email}
              onChange={(event) => setEmail(event.target.value)}
            />
            {emailSuggestion ? (
              <p className="mt-1.5 text-xs text-ink-2/70 dark:text-paper/50">
                Did you mean{" "}
                <button
                  type="button"
                  onClick={() => setEmail(emailSuggestion)}
                  className="font-bold text-tomato hover:underline"
                >
                  {emailSuggestion}
                </button>
                ?
              </p>
            ) : null}
          </div>

          <div>
            <label htmlFor="password" className="label">
              Password
            </label>
            <input
              id="password"
              name="password"
              type="password"
              required
              minLength={PASSWORD_MIN_LENGTH}
              maxLength={PASSWORD_MAX_LENGTH}
              autoComplete="new-password"
              className="input"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />
            <p className="mt-1.5 text-xs text-ink-2/70 dark:text-paper/50">
              {PASSWORD_MIN_LENGTH}–{PASSWORD_MAX_LENGTH} characters.
            </p>
          </div>

          <div>
            <label htmlFor="confirmPassword" className="label">
              Confirm password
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
              value={confirmPassword}
              onChange={(event) => setConfirmPassword(event.target.value)}
            />
          </div>

          <button
            type="submit"
            disabled={pending || retryAfter > 0}
            className="btn btn-primary w-full"
          >
            {retryAfter > 0
              ? `Try again in ${retryAfter}s`
              : pending
                ? "Creating…"
                : "Create account"}
          </button>
        </form>
        )}

        <p className="mt-6 text-center text-sm text-ink-2 dark:text-paper/60">
          Already have an account?{" "}
          <Link href="/login" className="font-bold text-tomato hover:underline">
            Sign in
          </Link>
        </p>
      </div>
    </div>
  );
}
