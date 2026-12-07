"use client";

import Link from "next/link";
import { useRouter } from "next/navigation";
import { signIn } from "next-auth/react";
import { type FormEvent, useState, useSyncExternalStore } from "react";

import { PASSWORD_MAX_LENGTH } from "@/lib/password-policy";

const DEMO = { email: "demo@example.com", password: "demo1234" };

const subscribe = () => () => {};
const getExpiredSnapshot = () =>
  new URLSearchParams(window.location.search).get("reason") === "expired";
const getServerSnapshot = () => false;

export default function LoginPage() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState("");
  const [pending, setPending] = useState(false);
  const expired = useSyncExternalStore(
    subscribe,
    getExpiredSnapshot,
    getServerSnapshot
  );
  const notice = expired
    ? "Your session expired. Please sign in again."
    : "";
  const router = useRouter();

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setPending(true);
    setError("");

    const res = await signIn("credentials", {
      redirect: false,
      email,
      password,
    });

    if (res?.error) {
      setError("Invalid email or password.");
      setPending(false);
      return;
    }

    router.push("/");
    router.refresh();
  };

  return (
    <div className="mx-auto grid max-w-4xl gap-8 py-6 md:grid-cols-2 md:items-center">
      <div className="hidden md:block">
        <span className="chip">Welcome back</span>
        <h1 className="mt-4 text-4xl leading-tight font-black tracking-tight">
          Pick up where you left off.
        </h1>
        <p className="mt-3 text-ink-2 dark:text-paper/70">
          Your watchlist, your reviews, and every take you have not read yet.
        </p>
        <p className="mt-6 rounded-2xl bg-honey-2 px-4 py-3 text-sm font-semibold text-ink">
          Demo account — {DEMO.email} / {DEMO.password}
        </p>
      </div>

      <div className="card px-6 py-8">
        <h2 className="text-2xl font-black tracking-tight">Sign in</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
          Use your e-mail address, or the demo account.
        </p>

        {notice ? (
          <p role="status" className="mt-4 rounded-2xl bg-honey-2 px-3 py-2 text-sm font-semibold text-ink">
            {notice}
          </p>
        ) : null}

        <form onSubmit={handleSubmit} method="POST" className="mt-6 space-y-4">
          {error ? (
            <div className="space-y-2">
              <p role="alert" className="rounded-2xl bg-tomato-2 px-3 py-2 text-sm font-semibold text-tomato dark:bg-tomato/20">
                {error}
              </p>
              <p className="text-sm text-ink-2 dark:text-paper/60">
                Just signed up? Confirm your email address first.{" "}
                <Link
                  href="/verify-email"
                  className="font-semibold text-tomato hover:underline"
                >
                  Send the activation link again
                </Link>
              </p>
            </div>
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
              maxLength={PASSWORD_MAX_LENGTH}
              autoComplete="current-password"
              className="input"
              value={password}
              onChange={(event) => setPassword(event.target.value)}
            />
            <p className="mt-1.5 text-right text-sm">
              <Link
                href="/forgot-password"
                className="font-semibold text-tomato hover:underline"
              >
                Forgot password?
              </Link>
            </p>
          </div>

          <button type="submit" disabled={pending} className="btn btn-primary w-full">
            {pending ? "Signing in…" : "Sign in"}
          </button>
        </form>

        <p className="mt-6 text-center text-sm text-ink-2 dark:text-paper/60">
          New here?{" "}
          <Link href="/register" className="font-bold text-tomato hover:underline">
            Create an account
          </Link>
        </p>
      </div>
    </div>
  );
}
