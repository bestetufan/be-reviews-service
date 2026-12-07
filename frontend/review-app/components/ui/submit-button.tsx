"use client";

import type { ReactNode } from "react";
import { useFormStatus } from "react-dom";

export default function SubmitButton({
  children,
  pendingLabel = "Working…",
  className = "btn btn-primary w-full",
  disabled = false,
}: {
  children: ReactNode;
  pendingLabel?: string;
  className?: string;
  /** Keeps the button inactive while the form holds no change to submit. */
  disabled?: boolean;
}) {
  const { pending } = useFormStatus();

  return (
    <button
      type="submit"
      disabled={pending || disabled}
      className={className}
    >
      {pending ? pendingLabel : children}
    </button>
  );
}
