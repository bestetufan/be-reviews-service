"use client";

import { useActionState, useRef, useState } from "react";

import {
  getItemForEditAction,
  manageItemAction,
  searchImagesAction,
} from "@/app/actions";
import { idleFormState, type FormState } from "@/lib/form-state";
import { canSearchImages } from "@/lib/image-search";
import useImageLoadError from "@/lib/use-image-load-error";
import type {
  CategoryModel,
  GenreModel,
  ImageCandidateModel,
  ItemModel,
  ItemOptionModel,
} from "@/types/models";
import CrudActionButton from "./crud-action-button";
import GenrePicker from "./genre-picker";
import ItemPicker from "./item-picker";

type SearchStatus = "idle" | "loading" | "done" | "error";
type LoadStatus = "idle" | "loading" | "error";

export default function AdminItemCrudForm({
  initialItem,
  categories,
  genreOptions = [],
  imageSearchCategories,
}: {
  initialItem?: ItemModel;
  categories: CategoryModel[];
  genreOptions?: GenreModel[];
  imageSearchCategories: string[];
}) {
  const [selectedItem, setSelectedItem] = useState<ItemOptionModel | null>(
    initialItem
      ? {
          id: initialItem.id,
          name: initialItem.name,
          categoryName: initialItem.categoryName,
        }
      : null
  );
  const [name, setName] = useState(initialItem?.name ?? "");
  const [categoryId, setCategoryId] = useState(
    initialItem ? String(initialItem.categoryId) : ""
  );
  const [imageUrl, setImageUrl] = useState(initialItem?.imageUrl ?? "");
  const [genres, setGenres] = useState<string[]>(initialItem?.genres ?? []);
  const [releaseDate, setReleaseDate] = useState(
    initialItem?.releaseDate?.slice(0, 10) ?? ""
  );
  const [description, setDescription] = useState(initialItem?.description ?? "");
  const [formKey, setFormKey] = useState(0);
  const [loadStatus, setLoadStatus] = useState<LoadStatus>("idle");
  const [loadMessage, setLoadMessage] = useState<string>();
  const [searchStatus, setSearchStatus] = useState<SearchStatus>("idle");
  const [searchMessage, setSearchMessage] = useState<string>();
  const [candidates, setCandidates] = useState<ImageCandidateModel[]>([]);
  const [panelOpen, setPanelOpen] = useState(false);
  // The action result describes the previous submit. Once the user starts the
  // next item, it no longer applies and has to leave the form.
  const [resultDismissed, setResultDismissed] = useState(false);
  // A slow load must not fill the form of the item the user picked next.
  const loadTicket = useRef(0);

  // One state decides the mode: no selection creates, a selection edits.
  const isEditing = selectedItem !== null;

  const [state, formAction] = useActionState(
    async (previous: FormState, formData: FormData) => {
      const next = await manageItemAction(previous, formData);

      setResultDismissed(false);

      // A successful create empties the form for the next entry. An update
      // keeps the values that were just saved, so the page does not look reset.
      if (next.status === "success" && !isEditing) {
        resetFields();
      }

      return next;
    },
    idleFormState
  );

  const selectedCategory = categories.find(
    (category) => String(category.id) === categoryId
  );
  const searchEnabled = canSearchImages(
    selectedCategory?.name,
    name,
    imageSearchCategories
  );
  const loadingImages = searchStatus === "loading";
  const trimmedImageUrl = imageUrl.trim();
  const {
    imageRef: imagePreviewRef,
    hasError: imagePreviewError,
    hasLoaded: imagePreviewLoaded,
    onError: imagePreviewErrorHandler,
    onLoad: imagePreviewLoadHandler,
  } = useImageLoadError(trimmedImageUrl || undefined);

  function clearFields() {
    setName("");
    setCategoryId("");
    setImageUrl("");
    setGenres([]);
    setReleaseDate("");
    setDescription("");
    setPanelOpen(false);
    setSearchStatus("idle");
    setCandidates([]);
    setSearchMessage(undefined);
  }

  function fillFields(item: ItemModel) {
    setName(item.name);
    setCategoryId(String(item.categoryId));
    setImageUrl(item.imageUrl ?? "");
    setGenres(item.genres);
    setReleaseDate(item.releaseDate?.slice(0, 10) ?? "");
    setDescription(item.description ?? "");
    setPanelOpen(false);
    setSearchStatus("idle");
    setCandidates([]);
    setSearchMessage(undefined);
  }

  /**
   * Back to create mode with an empty form. Used by the picker's ✕ and after a
   * successful create.
   */
  function resetFields() {
    loadTicket.current++;
    setSelectedItem(null);
    clearFields();
    setFormKey((key) => key + 1);
    setLoadStatus("idle");
    setLoadMessage(undefined);
  }

  /**
   * The picker only knows the id and the label, so the rest of the fields are
   * fetched here. The form stays disabled until the load settles.
   */
  async function selectItem(option: ItemOptionModel) {
    const ticket = ++loadTicket.current;

    setSelectedItem(option);
    setLoadStatus("loading");
    setLoadMessage(undefined);
    setResultDismissed(true);
    clearFields();

    const result = await getItemForEditAction(option.id);

    if (ticket !== loadTicket.current) {
      return;
    }

    if (result.status === "error") {
      setLoadStatus("error");
      setLoadMessage(result.message);
      return;
    }

    fillFields(result.item);
    setLoadStatus("idle");
  }

  function dismissResult() {
    setResultDismissed(true);
  }

  async function runSearch() {
    if (!searchEnabled || loadingImages) {
      return;
    }

    setPanelOpen(true);
    setSearchStatus("loading");
    setCandidates([]);
    setSearchMessage(undefined);

    const result = await searchImagesAction(Number(categoryId), name);

    if (result.status === "ok") {
      setCandidates(result.candidates);
      setSearchStatus("done");
      return;
    }

    setSearchStatus("error");
    setSearchMessage(result.message);
  }

  function pickCandidate(candidate: ImageCandidateModel) {
    setImageUrl(candidate.imageUrl);
    setPanelOpen(false);
    dismissResult();
  }

  return (
    <section id="item-form" className="card scroll-mt-24 p-5 sm:p-6">
      <div>
        <span className="text-xs font-bold tracking-[0.14em] text-tomato uppercase">
          Catalogue
        </span>
        <h2 className="mt-2 text-2xl font-black">Items</h2>
        <p className="mt-1 text-sm text-ink-2 dark:text-paper/70">
          Add an item, or search for one to update or delete it.
        </p>
      </div>

      <div className="mt-5">
        <label htmlFor="selected-item" className="label">
          Existing item <span className="font-normal">(optional)</span>
        </label>
        <ItemPicker
          id="selected-item"
          selected={selectedItem}
          onSelect={selectItem}
          onClear={resetFields}
          disabled={loadStatus === "loading"}
        />
        {loadStatus === "loading" ? (
          <p role="status" className="mt-1 text-sm text-ink-2 dark:text-paper/70">
            Loading “{selectedItem?.name}”…
          </p>
        ) : null}
        {loadStatus === "error" ? (
          <p role="alert" className="mt-1 text-sm font-semibold text-tomato">
            {loadMessage}{" "}
            <button
              type="button"
              onClick={() => {
                if (selectedItem) {
                  void selectItem(selectedItem);
                }
              }}
              className="underline"
            >
              Try again
            </button>
          </p>
        ) : null}
      </div>

      <form
        key={`${selectedItem?.id ?? "new"}:${formKey}`}
        action={formAction}
        onReset={(event) => {
          // React resets the form after a server action. The hidden fields
          // (itemId, categoryId, genres) would fall back to their mount values,
          // so the reset is refused: the state above stays the only source.
          event.preventDefault();
        }}
        className="mt-4 space-y-4"
      >
        {selectedItem ? (
          <input type="hidden" name="itemId" value={selectedItem.id} />
        ) : null}

        <div>
          <label htmlFor="admin-item-name" className="label">
            Name
          </label>
          <input
            id="admin-item-name"
            name="name"
            required
            maxLength={50}
            value={name}
            onChange={(event) => {
              setName(event.target.value);
              dismissResult();
            }}
            placeholder="Blade Runner 2049"
            className="input"
          />
        </div>

        <div>
          <label htmlFor="admin-item-category" className="label">
            Category
          </label>
          <select
            id="admin-item-category"
            name={isEditing ? undefined : "categoryId"}
            required={!isEditing}
            disabled={isEditing}
            value={categoryId}
            onChange={(event) => {
              setCategoryId(event.target.value);
              dismissResult();
            }}
            className="input disabled:cursor-not-allowed disabled:opacity-60"
          >
            <option value="" disabled>
              Pick a category
            </option>
            {categories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </select>
          {isEditing ? (
            <>
              {/* A disabled control submits nothing, so the unchanged category
                  travels in a hidden field of its own. */}
              <input type="hidden" name="categoryId" value={categoryId} />
              <p className="mt-1 text-xs text-ink-2 dark:text-paper/60">
                The category cannot be changed while editing an item.
              </p>
            </>
          ) : null}
        </div>

        <div>
          <label htmlFor="admin-item-genres" className="label">
            Genres <span className="font-normal">(optional)</span>
          </label>
          <GenrePicker
            id="admin-item-genres"
            options={genreOptions}
            value={genres}
            onChange={(next) => {
              setGenres(next);
              dismissResult();
            }}
          />
        </div>

        <div>
          <label htmlFor="admin-item-release" className="label">
            Release date <span className="font-normal">(optional)</span>
          </label>
          <input
            id="admin-item-release"
            name="releaseDate"
            type="date"
            value={releaseDate}
            onChange={(event) => {
              setReleaseDate(event.target.value);
              dismissResult();
            }}
            className="input"
          />
        </div>

        <div>
          <label htmlFor="admin-item-description" className="label">
            Description <span className="font-normal">(optional)</span>
          </label>
          <textarea
            id="admin-item-description"
            name="description"
            rows={3}
            maxLength={200}
            value={description}
            placeholder="One line about what it is"
            onChange={(event) => {
              setDescription(event.target.value);
              dismissResult();
            }}
            className="input resize-y"
          />
        </div>

        <div>
          <label htmlFor="admin-item-image" className="label">
            Image URL <span className="font-normal">(optional)</span>
          </label>
          <div className="flex flex-wrap items-start gap-2">
            <input
              id="admin-item-image"
              name="imageUrl"
              type="url"
              inputMode="url"
              maxLength={500}
              value={imageUrl}
              onChange={(event) => {
                setImageUrl(event.target.value);
                dismissResult();
              }}
              placeholder="https://example.com/poster.jpg"
              className="input flex-1"
            />
            <button
              type="button"
              onClick={runSearch}
              disabled={!searchEnabled || loadingImages}
              className="btn btn-ghost"
            >
              {loadingImages ? "Searching…" : "Search images"}
            </button>
          </div>
          {!searchEnabled ? (
            <p className="mt-1 text-xs text-ink-2 dark:text-paper/60">
              {imageSearchCategories.length === 0
                ? "Automatic image search is not available for any category yet."
                : `Search works for ${imageSearchCategories.join(
                    ", "
                  )} once the name has at least two characters.`}
            </p>
          ) : null}

          {panelOpen ? (
            <div className="mt-3 rounded-xl border border-edge bg-paper/60 p-3 dark:border-edge-dark dark:bg-night/40">
              <div className="flex items-center justify-between gap-3">
                <p className="text-sm font-semibold">
                  {selectedCategory?.name ?? "Category"} posters
                </p>
                <button
                  type="button"
                  onClick={() => setPanelOpen(false)}
                  className="text-xs font-semibold text-ink-2 hover:text-tomato dark:text-paper/60"
                >
                  Close
                </button>
              </div>

              {loadingImages ? (
                <p role="status" className="mt-2 text-sm text-ink-2 dark:text-paper/70">
                  Searching for “{name.trim()}”…
                </p>
              ) : null}

              {searchStatus === "error" ? (
                <p role="alert" className="mt-2 text-sm font-semibold text-tomato">
                  {searchMessage}
                </p>
              ) : null}

              {searchStatus === "done" && candidates.length === 0 ? (
                <p className="mt-2 text-sm text-ink-2 dark:text-paper/70">
                  No posters found for that title.
                </p>
              ) : null}

              {candidates.length > 0 ? (
                <ul className="mt-2 grid grid-cols-2 gap-2 sm:grid-cols-3">
                  {candidates.map((candidate) => (
                    <li
                      key={`${candidate.sourceName}-${candidate.externalId ?? candidate.imageUrl}`}
                    >
                      <button
                        type="button"
                        onClick={() => pickCandidate(candidate)}
                        className="w-full rounded-lg border border-edge p-1 text-left hover:border-tomato dark:border-edge-dark dark:hover:border-tomato"
                      >
                        {/* eslint-disable-next-line @next/next/no-img-element -- the poster host is not known ahead of time */}
                        <img
                          src={candidate.imageUrl}
                          alt=""
                          loading="lazy"
                          referrerPolicy="no-referrer"
                          className="aspect-[2/3] w-full rounded object-cover"
                        />
                        <span className="mt-1 line-clamp-2 block text-xs font-semibold">
                          {candidate.title}
                        </span>
                        <span className="block text-[11px] text-ink-2 dark:text-paper/60">
                          {candidate.year ?? "Year unknown"}
                        </span>
                      </button>
                    </li>
                  ))}
                </ul>
              ) : null}
            </div>
          ) : null}

          {trimmedImageUrl ? (
            <div className="mt-3">
              {imagePreviewError ? (
                <p className="text-xs font-semibold text-tomato">
                  Image could not be loaded.
                </p>
              ) : (
                // The frame stays hidden until the image loads, so a slow or
                // broken address never leaves an empty box in the form.
                <div
                  className={`w-24 overflow-hidden rounded-lg border border-edge dark:border-edge-dark ${
                    imagePreviewLoaded ? "" : "hidden"
                  }`}
                >
                  {/* eslint-disable-next-line @next/next/no-img-element -- the poster host is not known ahead of time */}
                  <img
                    ref={imagePreviewRef}
                    src={trimmedImageUrl}
                    alt=""
                    loading="eager"
                    referrerPolicy="no-referrer"
                    onError={imagePreviewErrorHandler}
                    onLoad={imagePreviewLoadHandler}
                    className="aspect-[2/3] w-full object-cover"
                  />
                </div>
              )}
            </div>
          ) : null}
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
            label="Add item"
            pendingLabel="Adding…"
            className="btn btn-primary"
            disabled={
              categories.length === 0 || isEditing || loadStatus === "loading"
            }
          />
          <CrudActionButton
            intent="update"
            label="Update item"
            pendingLabel="Saving…"
            disabled={!isEditing || loadStatus !== "idle"}
          />
          <CrudActionButton
            intent="delete"
            label="Delete item"
            pendingLabel="Deleting…"
            destructive
            disabled={!isEditing || loadStatus !== "idle"}
            confirmation={
              selectedItem
                ? `Delete "${selectedItem.name}" from the catalogue?`
                : undefined
            }
          />
        </div>
        {categories.length === 0 ? (
          <p className="text-sm text-ink-2 dark:text-paper/60">
            Create a category before adding or editing an item.
          </p>
        ) : null}
      </form>
    </section>
  );
}
