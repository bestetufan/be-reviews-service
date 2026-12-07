"use client";

import type { ReactNode } from "react";

import ConfirmSubmitButton from "./confirm-submit-button";

/**
 * The submit button shared by the admin and list forms. A destructive action
 * passes a `confirmation` string; the button then opens the in-app dialog and
 * submits the same form only after the user confirms.
 */
export default function CrudActionButton({
  intent,
  label,
  pendingLabel,
  className = "btn btn-ghost",
  disabled = false,
  destructive = false,
  confirmation,
}: {
  intent: "create" | "update" | "delete";
  label: ReactNode;
  pendingLabel?: string;
  className?: string;
  disabled?: boolean;
  destructive?: boolean;
  confirmation?: string;
}) {
  return (
    <ConfirmSubmitButton
      name="intent"
      value={intent}
      pendingLabel={pendingLabel}
      className={className}
      disabled={disabled}
      destructive={destructive}
      confirmation={confirmation}
    >
      {label}
    </ConfirmSubmitButton>
  );
}
