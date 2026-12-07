import Link from "next/link";

/** Query values that travel with the page number; empty values stay out. */
type Query = Record<string, string | readonly string[] | undefined>;

function hrefFor(
  basePath: string,
  query: Query,
  page: number,
  hash?: string
): string {
  const params = new URLSearchParams();

  for (const [key, value] of Object.entries(query)) {
    const values = typeof value === "string" ? [value] : (value ?? []);
    for (const entry of values) {
      if (entry) {
        params.append(key, entry);
      }
    }
  }
  if (page > 1) {
    params.set("page", String(page));
  }

  const queryString = params.toString();
  return `${basePath}${queryString ? `?${queryString}` : ""}${hash ?? ""}`;
}

export default function Pagination({
  basePath,
  query,
  pageIndex,
  totalPages,
  hash,
}: {
  basePath: string;
  query: Query;
  pageIndex: number;
  totalPages: number;
  hash?: string;
}) {
  if (totalPages <= 1) {
    return null;
  }

  const pages: (number | "ellipsis")[] =
    totalPages <= 5
      ? Array.from({ length: totalPages }, (_, index) => index + 1)
      : pageIndex <= 3
        ? [1, 2, 3, "ellipsis", totalPages]
        : pageIndex >= totalPages - 2
          ? [1, "ellipsis", totalPages - 2, totalPages - 1, totalPages]
          : [
              1,
              "ellipsis",
              pageIndex - 1,
              pageIndex,
              pageIndex + 1,
              "ellipsis",
              totalPages,
            ];

  return (
    <nav
      aria-label="Pagination"
      className="mt-10 flex flex-wrap items-center justify-center gap-2"
    >
      {pageIndex > 1 ? (
        <Link
          href={hrefFor(basePath, query, pageIndex - 1, hash)}
          aria-label="Previous page"
          className="btn btn-ghost"
        >
          ← Previous
        </Link>
      ) : (
        <span aria-hidden="true" />
      )}

      <div className="flex items-center gap-1" aria-label="Pages">
        <span className="mr-1 text-sm font-semibold text-ink-2 dark:text-paper/60">
          Page
        </span>
        {pages.map((page, index) =>
          page === "ellipsis" ? (
            <span
              key={`ellipsis-${index}`}
              aria-hidden="true"
              className="px-1 text-sm text-ink-2 dark:text-paper/60"
            >
              …
            </span>
          ) : page === pageIndex ? (
            <span
              key={page}
              aria-current="page"
              aria-label={`Page ${page}`}
              className="grid size-9 place-items-center rounded-full bg-ink text-sm font-bold text-paper dark:bg-paper dark:text-ink"
            >
              {page}
            </span>
          ) : (
            <Link
              key={page}
              href={hrefFor(basePath, query, page, hash)}
              aria-label={`Page ${page}`}
              className="grid size-9 place-items-center rounded-full text-sm font-semibold text-ink-2 transition hover:bg-paper-2 dark:text-paper/70 dark:hover:bg-night-2"
            >
              {page}
            </Link>
          )
        )}
      </div>

      {pageIndex < totalPages ? (
        <Link
          href={hrefFor(basePath, query, pageIndex + 1, hash)}
          aria-label="Next page"
          className="btn btn-ghost"
        >
          Next →
        </Link>
      ) : (
        <span aria-hidden="true" />
      )}
    </nav>
  );
}
