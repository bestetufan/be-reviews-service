import Link from "next/link";

export default function NotFound() {
  return (
    <div className="card mx-auto max-w-lg px-6 py-14 text-center">
      <p className="text-4xl" aria-hidden="true">
        🕳️
      </p>
      <h1 className="mt-4 text-2xl font-black tracking-tight">
        This one is not on the shelf
      </h1>
      <p className="mt-2 text-sm leading-6 text-ink-2 dark:text-paper/70">
        The page you were looking for does not exist, or the item was removed.
      </p>
      <Link href="/" className="btn btn-primary mt-6">
        Back to everything
      </Link>
    </div>
  );
}
