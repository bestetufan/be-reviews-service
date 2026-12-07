"use client";

import { useActionState, useState } from "react";

import { manageCategoryAction } from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import type { CategoryModel } from "@/types/models";
import CrudActionButton from "./crud-action-button";

export default function AdminCategoryCrudForm({
  categories,
}: {
  categories: CategoryModel[];
}) {
  const [selectedId, setSelectedId] = useState("");
  const [resultDismissed, setResultDismissed] = useState(false);
  const [state, formAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await manageCategoryAction(previous, formData);

      setResultDismissed(false);
      if (next.status === "success") {
        setSelectedId("");
      }

      return next;
    },
    idleFormState
  );
  const selectedCategory = categories.find(
    (category) => String(category.id) === selectedId
  );

  return (
    <section id="category-form" className="card scroll-mt-24 p-5 sm:p-6">
      <div>
        <span className="text-xs font-bold tracking-[0.14em] text-tomato uppercase">
          Organisation
        </span>
        <h2 className="mt-2 text-2xl font-black">Categories</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/70">
          Add a category, or select one to rename or delete it.
        </p>
      </div>

      <div className="mt-5">
        <label htmlFor="selected-category" className="label">
          Existing category <span className="font-normal">(optional)</span>
        </label>
        <select
          id="selected-category"
          value={selectedId}
          onChange={(event) => {
            setSelectedId(event.target.value);
            setResultDismissed(true);
          }}
          className="input"
        >
          <option value="">Add a new category</option>
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </select>
      </div>

      <form
        key={selectedId || "new"}
        action={formAction}
        className="mt-4 space-y-4"
      >
        {selectedCategory ? (
          <input
            type="hidden"
            name="categoryId"
            value={selectedCategory.id}
          />
        ) : null}

        <div>
          <label htmlFor="admin-category-name" className="label">
            Name
          </label>
          <input
            id="admin-category-name"
            name="name"
            required
            maxLength={50}
            defaultValue={selectedCategory?.name ?? ""}
            onChange={() => setResultDismissed(true)}
            placeholder="Books"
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
            label="Add category"
            pendingLabel="Adding…"
            className="btn btn-primary"
          />
          <CrudActionButton
            intent="update"
            label="Update category"
            pendingLabel="Saving…"
            disabled={!selectedCategory}
          />
          <CrudActionButton
            intent="delete"
            label="Delete category"
            pendingLabel="Deleting…"
            destructive
            disabled={!selectedCategory}
            confirmation={
              selectedCategory
                ? `Delete the "${selectedCategory.name}" category?`
                : undefined
            }
          />
        </div>
        <p className="text-sm text-ink-2 dark:text-paper/60">
          A category cannot be deleted while it contains items.
        </p>
      </form>
    </section>
  );
}
