import type { ReactNode } from "react";

export default function EmptyState({
  emoji,
  title,
  description,
  action,
}: {
  emoji: string;
  title: string;
  description: string;
  action?: ReactNode;
}) {
  return (
    <div className="card flex flex-col items-center gap-3 px-6 py-14 text-center">
      <span className="text-3xl" aria-hidden="true">
        {emoji}
      </span>
      <h3 className="text-lg font-bold tracking-tight">{title}</h3>
      <p className="max-w-sm text-sm leading-6 text-ink-2 dark:text-paper/70">
        {description}
      </p>
      {action}
    </div>
  );
}
