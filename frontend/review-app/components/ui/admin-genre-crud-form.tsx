"use client";

import { useActionState, useState } from "react";

import { manageGenreAction } from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import type { GenreManagementModel } from "@/types/models";
import CrudActionButton from "./crud-action-button";

export default function AdminGenreCrudForm({
  genres,
}: {
  genres: GenreManagementModel[];
}) {
  const [selectedId, setSelectedId] = useState("");
  const [resultDismissed, setResultDismissed] = useState(false);
  const [state, formAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await manageGenreAction(previous, formData);

      setResultDismissed(false);
      if (next.status === "success") {
        setSelectedId("");
      }

      return next;
    },
    idleFormState
  );
  const selectedGenre = genres.find(
    (genre) => String(genre.id) === selectedId
  );

  return (
    <section id="genre-form" className="card scroll-mt-24 p-5 sm:p-6">
      <div>
        <span className="text-xs font-bold tracking-[0.14em] text-tomato uppercase">
          Organisation
        </span>
        <h2 className="mt-2 text-2xl font-black">Genres</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/70">
          Add a genre, or select one to rename or delete it.
        </p>
      </div>

      <div className="mt-5">
        <label htmlFor="selected-genre" className="label">
          Existing genre <span className="font-normal">(optional)</span>
        </label>
        <select
          id="selected-genre"
          value={selectedId}
          onChange={(event) => {
            setSelectedId(event.target.value);
            setResultDismissed(true);
          }}
          className="input"
        >
          <option value="">Add a new genre</option>
          {genres.map((genre) => (
            <option key={genre.id} value={genre.id}>
              {genre.name} ({genre.itemCount}{" "}
              {genre.itemCount === 1 ? "item" : "items"})
            </option>
          ))}
        </select>
      </div>

      {genres.length === 0 ? (
        <p className="mt-4 text-sm text-ink-2 dark:text-paper/70">
          No genres yet. Create one below or add one while editing an item.
        </p>
      ) : null}

      <form
        key={selectedId || "new"}
        action={formAction}
        className="mt-4 space-y-4"
      >
        {selectedGenre ? (
          <input type="hidden" name="genreId" value={selectedGenre.id} />
        ) : null}

        <div>
          <label htmlFor="admin-genre-name" className="label">
            Name
          </label>
          <input
            id="admin-genre-name"
            name="name"
            required
            maxLength={30}
            defaultValue={selectedGenre?.name ?? ""}
            onChange={() => setResultDismissed(true)}
            placeholder="Sci-Fi"
            className="input"
          />
        </div>

        {state.status === "error" && !resultDismissed ? (
          <p role="alert" className="text-sm font-semibold text-tomato">
            {state.message}
          </p>
        ) : null}
        {state.status === "success" && !resultDismissed ? (
          <p
            role="status"
            className="text-sm font-semibold text-teal dark:text-teal-lite"
          >
            {state.message}
          </p>
        ) : null}

        <div className="flex flex-wrap gap-2 border-t border-edge pt-4 dark:border-edge-dark">
          <CrudActionButton
            intent="create"
            label="Add genre"
            pendingLabel="Adding…"
            className="btn btn-primary"
          />
          <CrudActionButton
            intent="update"
            label="Update genre"
            pendingLabel="Saving…"
            disabled={!selectedGenre}
          />
          <CrudActionButton
            intent="delete"
            label="Delete genre"
            pendingLabel="Deleting…"
            destructive
            disabled={!selectedGenre || selectedGenre.itemCount > 0}
            confirmation={
              selectedGenre
                ? `Delete the "${selectedGenre.name}" genre?`
                : undefined
            }
          />
        </div>
        <p className="text-sm text-ink-2 dark:text-paper/60">
          Only genres that no items use can be deleted.
        </p>
      </form>
    </section>
  );
}
