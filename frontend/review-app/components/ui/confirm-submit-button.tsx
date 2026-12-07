"use client";

import {
  useCallback,
  useRef,
  useState,
  type MouseEvent,
  type ReactNode,
} from "react";
import { useFormStatus } from "react-dom";

import ConfirmDialog from "./confirm-dialog";

/**
 * A submit button that asks for confirmation in an in-app dialog before it
 * submits its form. The optional `name`/`value` pair travels with the submit,
 * so forms that route on the clicked button keep working after the dialog.
 */
export default function ConfirmSubmitButton({
  children,
  pendingLabel,
  className = "btn btn-ghost",
  disabled = false,
  destructive = false,
  confirmation,
  confirmationTitle = "Are you sure?",
  confirmLabel = "Delete",
  name,
  value,
}: {
  children: ReactNode;
  pendingLabel?: string;
  className?: string;
  disabled?: boolean;
  destructive?: boolean;
  confirmation?: string;
  confirmationTitle?: string;
  confirmLabel?: string;
  name?: string;
  value?: string;
}) {
  const { pending } = useFormStatus();
  const button = useRef<HTMLButtonElement>(null);
  const [confirming, setConfirming] = useState(false);

  const closeDialog = useCallback(() => setConfirming(false), []);

  function handleClick(event: MouseEvent<HTMLButtonElement>) {
    if (!confirmation) {
      return;
    }

    event.preventDefault();
    setConfirming(true);
  }

  const handleConfirm = useCallback(() => {
    setConfirming(false);
    const form = button.current?.form;

    if (form) {
      form.requestSubmit(button.current ?? undefined);
    }
  }, []);

  return (
    <>
      <button
        ref={button}
        type="submit"
        name={name}
        value={value}
        disabled={disabled || pending}
        onClick={confirmation ? handleClick : undefined}
        className={
          destructive
            ? `${className} border border-tomato/30 text-tomato hover:bg-tomato-2 dark:hover:bg-tomato/15`
            : className
        }
      >
        {pending ? (pendingLabel ?? "Working…") : children}
      </button>

      {confirmation ? (
        <ConfirmDialog
          open={confirming}
          title={confirmationTitle}
          message={confirmation}
          confirmLabel={confirmLabel}
          onConfirm={handleConfirm}
          onCancel={closeDialog}
        />
      ) : null}
    </>
  );
}
