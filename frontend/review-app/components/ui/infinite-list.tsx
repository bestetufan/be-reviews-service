"use client";

import {
  Children,
  useEffect,
  useRef,
  useState,
  type ReactNode,
} from "react";

/**
 * Shows the first batch of a list and appends the next batch when the reader
 * scrolls to the bottom. The explicit "Load more" button keeps the control
 * usable where IntersectionObserver is unavailable.
 *
 * The component is keyed by the active search/sort/filter combination on the
 * pages that use it, so a new query starts again from the first batch.
 */
export default function InfiniteList({
  children,
  className,
  batchSize = 10,
  loadMoreLabel = "Load more",
}: {
  children: ReactNode;
  className?: string;
  batchSize?: number;
  loadMoreLabel?: string;
}) {
  const items = Children.toArray(children);
  const [visible, setVisible] = useState(() =>
    Math.min(batchSize, items.length)
  );
  const sentinel = useRef<HTMLDivElement>(null);
  const total = items.length;
  // Deleting an item can leave the stored count above the new total; clamping
  // while rendering keeps the list correct without an extra state update.
  const shown = Math.min(visible, total);
  const hasMore = shown < total;

  useEffect(() => {
    if (!hasMore) {
      return;
    }

    const node = sentinel.current;
    if (!node || typeof IntersectionObserver === "undefined") {
      return;
    }

    const observer = new IntersectionObserver(
      (entries) => {
        if (entries.some((entry) => entry.isIntersecting)) {
          setVisible((current) => Math.min(current + batchSize, total));
        }
      },
      { rootMargin: "200px 0px" }
    );
    observer.observe(node);

    return () => observer.disconnect();
  }, [hasMore, batchSize, total, shown]);

  return (
    <>
      <ul className={className}>{items.slice(0, shown)}</ul>

      {hasMore ? (
        <div ref={sentinel} className="mt-6 flex justify-center">
          <button
            type="button"
            onClick={() =>
              setVisible((current) => Math.min(current + batchSize, total))
            }
            className="btn btn-ghost"
          >
            {loadMoreLabel}
          </button>
        </div>
      ) : null}
    </>
  );
}
