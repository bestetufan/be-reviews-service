"use client";

import { useRouter } from "next/navigation";
import { createPortal } from "react-dom";
import {
  useCallback,
  useId,
  useActionState,
  useEffect,
  useRef,
  useState,
  useTransition,
  type ChangeEvent,
} from "react";

import {
  removeProfilePhotoAction,
  saveProfilePhotoAction,
} from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import { PROFILE_IMAGE_TYPES, profileImageError } from "@/lib/profile-image";
import UserAvatar from "./user-avatar";

export default function ProfileForm({
  imageUrl,
  username,
  onSaved,
}: {
  imageUrl: string;
  username: string;
  onSaved?: () => void;
}) {
  const router = useRouter();
  const titleId = useId();
  const menuId = useId();
  const fileInput = useRef<HTMLInputElement>(null);
  const editButton = useRef<HTMLButtonElement>(null);
  const confirmButton = useRef<HTMLButtonElement>(null);
  const [menuOpen, setMenuOpen] = useState(false);
  const [previewOpen, setPreviewOpen] = useState(false);
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [filePreview, setFilePreview] = useState<string | null>(null);
  const [fileError, setFileError] = useState<string | null>(null);
  const [uploadState, setUploadState] = useState<FormState>(idleFormState);
  const [isUploading, startUpload] = useTransition();
  const [removeState, removeAction, isRemoving] = useActionState(
    async () => {
      const next = await removeProfilePhotoAction();

      if (next.status === "success") {
        setMenuOpen(false);
        setFilePreview(null);
        if (fileInput.current) {
          fileInput.current.value = "";
        }
        router.refresh();
        onSaved?.();
      }

      return next;
    },
    idleFormState
  );

  const closePreview = useCallback(() => {
    setPreviewOpen(false);
    setSelectedFile(null);
    setFilePreview(null);
    setFileError(null);
    if (fileInput.current) {
      fileInput.current.value = "";
    }
    editButton.current?.focus();
  }, []);

  useEffect(() => {
    if (!filePreview) {
      return;
    }

    return () => URL.revokeObjectURL(filePreview);
  }, [filePreview]);

  useEffect(() => {
    if (!previewOpen) {
      return;
    }

    confirmButton.current?.focus();
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === "Escape") {
        event.preventDefault();
        closePreview();
      }
    }

    document.addEventListener("keydown", handleKeyDown);
    return () => document.removeEventListener("keydown", handleKeyDown);
  }, [closePreview, previewOpen]);

  function handleFileChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    setFileError(null);
    setUploadState(idleFormState);
    setSelectedFile(null);
    setFilePreview(null);

    if (!file) {
      return;
    }

    const problem = profileImageError(file);
    if (problem) {
      setFileError(problem);
      event.target.value = "";
      return;
    }

    setSelectedFile(file);
    setFilePreview(URL.createObjectURL(file));
    setPreviewOpen(true);
  }

  function setNewProfilePhoto() {
    if (!selectedFile || isUploading) {
      return;
    }

    const formData = new FormData();
    formData.set("file", selectedFile);

    startUpload(async () => {
      const next = await saveProfilePhotoAction(uploadState, formData);
      setUploadState(next);

      if (next.status === "success") {
        setPreviewOpen(false);
        setMenuOpen(false);
        setFileError(null);
        setSelectedFile(null);
        setFilePreview(null);
        if (fileInput.current) {
          fileInput.current.value = "";
        }
        router.refresh();
        onSaved?.();
      }
    });
  }

  return (
    <section className="card relative flex h-[28rem] flex-col items-center p-5 sm:p-6">
      <header className="w-64 max-w-full text-left">
        <h2 className="text-xl font-black tracking-tight">Profile photo</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/60">
          This is the photo that appears on your profile and next to your
          reviews.
        </p>
      </header>

      <div className="mt-4 flex flex-1 items-start justify-center">
        <div className="relative w-64 max-w-full">
          <UserAvatar
            imageUrl={imageUrl}
            username={username}
            size="hero"
            alt={`${username}'s profile`}
          />
          <button
            ref={editButton}
            type="button"
            aria-label="Edit profile photo"
            aria-haspopup="menu"
            aria-expanded={menuOpen}
            aria-controls={menuId}
            onClick={() => setMenuOpen((open) => !open)}
            className="absolute right-1 bottom-1 grid size-11 place-items-center rounded-full border-2 border-paper bg-ink text-paper shadow-md transition hover:bg-tomato focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-tomato dark:border-night dark:bg-paper dark:text-ink dark:hover:bg-tomato dark:hover:text-white"
          >
            <svg
              aria-hidden="true"
              viewBox="0 0 24 24"
              fill="none"
              className="size-5"
            >
              <path
                d="m15.5 5.5 3 3M4 20l4.4-.9L19.2 8.3a2.1 2.1 0 0 0-3-3L5.4 16.1 4 20Z"
                stroke="currentColor"
                strokeLinecap="round"
                strokeLinejoin="round"
                strokeWidth="1.8"
              />
            </svg>
          </button>

          {menuOpen ? (
            <div
              id={menuId}
              role="menu"
              aria-label="Profile photo options"
              className="absolute right-0 top-full z-10 mt-2 w-52 overflow-hidden rounded-xl border border-ink/10 bg-paper shadow-xl dark:border-paper/10 dark:bg-night"
            >
              <button
                type="button"
                role="menuitem"
                onClick={() => {
                  setMenuOpen(false);
                  fileInput.current?.click();
                }}
                className="w-full px-4 py-3 text-left text-sm font-semibold transition hover:bg-paper-2 dark:hover:bg-night-2"
              >
                Upload a photo
              </button>
              <form action={removeAction}>
                <button
                  type="submit"
                  role="menuitem"
                  disabled={!imageUrl || isRemoving}
                  className="w-full px-4 py-3 text-left text-sm font-semibold text-tomato transition hover:bg-paper-2 disabled:cursor-not-allowed disabled:opacity-40 dark:hover:bg-night-2"
                >
                  Remove photo
                </button>
              </form>
            </div>
          ) : null}
        </div>
      </div>

      {fileError ? (
        <p role="alert" className="text-center text-sm font-semibold text-tomato">
          {fileError}
        </p>
      ) : null}
      {removeState.status === "error" ? (
        <p role="alert" className="text-center text-sm font-semibold text-tomato">
          {removeState.message}
        </p>
      ) : null}
      {removeState.status === "success" ? (
        <p className="text-center text-sm font-semibold text-teal dark:text-teal-lite">
          {removeState.message}
        </p>
      ) : null}

      <input
        ref={fileInput}
        name="file"
        type="file"
        className="sr-only"
        aria-label="Choose a profile photo"
        accept={PROFILE_IMAGE_TYPES.join(",")}
        onChange={handleFileChange}
        tabIndex={-1}
      />

      {previewOpen && filePreview
        ? createPortal(
            <div
              role="presentation"
              onClick={closePreview}
              className="fixed inset-0 z-50 grid place-items-center bg-ink/55 p-4 backdrop-blur-sm"
            >
              <section
                role="dialog"
                aria-modal="true"
                aria-labelledby={titleId}
                onClick={(event) => event.stopPropagation()}
                className="card w-full max-w-md space-y-5 p-6 text-center shadow-2xl"
              >
                <h2
                  id={titleId}
                  className="text-xl font-black tracking-tight"
                >
                  Preview profile photo
                </h2>
                {/* eslint-disable-next-line @next/next/no-img-element -- preview of the selected local file */}
                <img
                  src={filePreview}
                  alt="Selected profile photo preview"
                  className="mx-auto size-56 rounded-full object-cover shadow-md"
                />
                {uploadState.status === "error" ? (
                  <p role="alert" className="text-sm font-semibold text-tomato">
                    {uploadState.message}
                  </p>
                ) : null}
                <div className="flex flex-wrap justify-center gap-3">
                  <button
                    type="button"
                    onClick={closePreview}
                    className="btn btn-ghost"
                  >
                    Cancel
                  </button>
                  <button
                    ref={confirmButton}
                    type="button"
                    onClick={setNewProfilePhoto}
                    disabled={isUploading}
                    className="btn btn-primary disabled:cursor-wait disabled:opacity-60"
                  >
                    {isUploading ? "Setting photo…" : "Set new profile photo"}
                  </button>
                </div>
              </section>
            </div>,
            document.body
          )
        : null}
    </section>
  );
}
