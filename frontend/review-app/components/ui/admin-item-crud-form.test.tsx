import {
  act,
  cleanup,
  createEvent,
  fireEvent,
  render,
} from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import { ITEM_PICKER_DEBOUNCE_MS } from "@/lib/item-picker";
import type { ItemModel, ItemOptionModel } from "@/types/models";
import AdminItemCrudForm from "./admin-item-crud-form";

const mocks = vi.hoisted(() => ({
  manageItemAction: vi.fn(),
  getItemForEditAction: vi.fn(),
  searchItemOptionsAction: vi.fn(),
}));

vi.mock("@/app/actions", () => ({
  manageItemAction: mocks.manageItemAction,
  getItemForEditAction: mocks.getItemForEditAction,
  searchItemOptionsAction: mocks.searchItemOptionsAction,
  searchImagesAction: async () => ({ status: "ok", candidates: [] }),
}));

afterEach(cleanup);

beforeEach(() => {
  mocks.manageItemAction.mockReset();
  mocks.manageItemAction.mockResolvedValue({ status: "idle" });
  mocks.getItemForEditAction.mockReset();
  mocks.getItemForEditAction.mockResolvedValue({ status: "ok", item: DUNE });
  mocks.searchItemOptionsAction.mockReset();
  mocks.searchItemOptionsAction.mockResolvedValue({
    status: "ok",
    options: [DUNE_OPTION],
  });
});

const DUNE: ItemModel = {
  id: 7,
  name: "Dune",
  description: "A desert planet",
  releaseDate: "2021-10-22T00:00:00+00:00",
  imageUrl: null,
  genres: [],
  categoryId: 1,
  categoryName: "Movies",
};

const DUNE_OPTION: ItemOptionModel = {
  id: 7,
  name: "Dune",
  categoryName: "Movies",
};

const ARRIVAL: ItemModel = {
  ...DUNE,
  id: 8,
  name: "Arrival",
  imageUrl: "https://example.com/arrival.jpg",
};

const ARRIVAL_OPTION: ItemOptionModel = {
  id: 8,
  name: "Arrival",
  categoryName: "Movies",
};

// The API returns categories in insertion order, and the seed data creates
// Series first. That makes it the default a reset would fall back to.
const CATEGORIES = [
  { id: 2, name: "Series" },
  { id: 1, name: "Movies" },
];

describe("AdminItemCrudForm image preview", () => {
  it("drops the frame of a broken image and keeps only the message", () => {
    const { container, getByLabelText, getByText } = render(
      <AdminItemCrudForm
        categories={[{ id: 1, name: "Movies" }]}
        imageSearchCategories={["Movies", "Series", "Anime"]}
      />
    );
    const imageInput = getByLabelText("Image URL (optional)");

    fireEvent.change(imageInput, {
      target: { value: "https://example.com/yok.jpg" },
    });

    const previewImage = container.querySelector("img");
    expect(previewImage).not.toBeNull();
    fireEvent.error(previewImage!);

    // A failed address must not leave an empty bordered box behind.
    expect(container.querySelector("img")).toBeNull();
    expect(container.querySelector(".w-24")).toBeNull();
    expect(getByText("Image could not be loaded.")).toBeTruthy();
  });

  it("shows the frame only once the image has loaded", () => {
    const { container, getByLabelText } = render(
      <AdminItemCrudForm
        categories={[{ id: 1, name: "Movies" }]}
        imageSearchCategories={["Movies"]}
      />
    );

    fireEvent.change(getByLabelText("Image URL (optional)"), {
      target: { value: "https://example.com/kapak.jpg" },
    });

    const frame = container.querySelector(".w-24");
    expect(frame).not.toBeNull();
    // `overflow-hidden` also contains the word, so the class list is checked
    // token by token.
    expect(frame!.classList.contains("hidden")).toBe(true);

    fireEvent.load(container.querySelector("img")!);

    expect(container.querySelector(".w-24")!.classList.contains("hidden")).toBe(
      false
    );
    expect(
      container.querySelector(".w-24 img")!.className
    ).toContain("aspect-[2/3]");
  });
});

describe("AdminItemCrudForm selector", () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function pickDune() {
    const input = document.querySelector<HTMLInputElement>(
      'input[id="selected-item"]'
    )!;

    fireEvent.change(input, { target: { value: "dune" } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(ITEM_PICKER_DEBOUNCE_MS);
      await Promise.resolve();
    });

    await act(async () => {
      fireEvent.click(document.querySelector('[role="option"]')!);
    });
  }

  it("prefills the fields, locks the category and enables update and delete", async () => {
    const { container, getByLabelText, getByRole } = render(
      <AdminItemCrudForm
        categories={CATEGORIES}
        imageSearchCategories={["Movies"]}
      />
    );

    await pickDune();

    expect((getByLabelText("Name") as HTMLInputElement).value).toBe("Dune");
    expect((getByLabelText("Category") as HTMLSelectElement).value).toBe("1");
    expect((getByLabelText("Category") as HTMLSelectElement).disabled).toBe(
      true
    );
    expect(
      (getByLabelText("Description (optional)") as HTMLTextAreaElement).value
    ).toBe("A desert planet");
    expect(
      (getByLabelText("Release date (optional)") as HTMLInputElement).value
    ).toBe("2021-10-22");
    expect(
      container.querySelector('input[name="itemId"]')!.getAttribute("value")
    ).toBe("7");
    // A disabled select submits nothing, so the unchanged category travels in
    // a hidden field of its own.
    expect(
      container.querySelector('input[name="categoryId"]')!.getAttribute("value")
    ).toBe("1");
    expect(
      (getByRole("button", { name: "Update item" }) as HTMLButtonElement)
        .disabled
    ).toBe(false);
    expect(
      (getByRole("button", { name: "Delete item" }) as HTMLButtonElement)
        .disabled
    ).toBe(false);
    // Creating is a different mode now.
    expect(
      (getByRole("button", { name: "Add item" }) as HTMLButtonElement).disabled
    ).toBe(true);
  });

  it("keeps the picked category when React resets the form after a save", async () => {
    const { container, getByLabelText } = render(
      <AdminItemCrudForm
        categories={CATEGORIES}
        imageSearchCategories={["Movies"]}
      />
    );

    await pickDune();

    const category = getByLabelText("Category") as HTMLSelectElement;
    expect(category.value).toBe("1");

    const form = container.querySelector("form")!;
    const reset = createEvent.reset(form);
    fireEvent(form, reset);

    // Without the guard the reset would select Series, the first category, so
    // a second update in the still-open form would save the wrong category.
    expect(reset.defaultPrevented).toBe(true);
    expect(category.value).toBe("1");
  });

  it("returns to create mode when the selection is cleared", async () => {
    const { container, getByLabelText, getByRole } = render(
      <AdminItemCrudForm
        categories={CATEGORIES}
        imageSearchCategories={["Movies"]}
      />
    );

    await pickDune();

    fireEvent.click(getByLabelText("Clear Dune"));

    expect((getByLabelText("Name") as HTMLInputElement).value).toBe("");
    expect(container.querySelector('input[name="itemId"]')).toBeNull();
    expect((getByLabelText("Category") as HTMLSelectElement).disabled).toBe(
      false
    );
    expect(
      (getByRole("button", { name: "Update item" }) as HTMLButtonElement)
        .disabled
    ).toBe(true);
    expect(
      (getByRole("button", { name: "Delete item" }) as HTMLButtonElement)
        .disabled
    ).toBe(true);
    expect(
      (getByRole("button", { name: "Add item" }) as HTMLButtonElement).disabled
    ).toBe(false);
  });

  it("starts with the item preselected without loading it again", () => {
    const { getByLabelText, getByRole } = render(
      <AdminItemCrudForm
        initialItem={DUNE}
        categories={CATEGORIES}
        imageSearchCategories={["Movies"]}
      />
    );

    expect((getByLabelText("Name") as HTMLInputElement).value).toBe("Dune");
    expect(getByLabelText("Clear Dune")).toBeTruthy();
    expect(
      (getByRole("button", { name: "Update item" }) as HTMLButtonElement)
        .disabled
    ).toBe(false);
    // The page already carries every field, so the picker must not ask again.
    expect(mocks.getItemForEditAction).not.toHaveBeenCalled();
  });

  it("eagerly loads a different item's image so its hidden preview can appear", async () => {
    const initialItem = { ...DUNE, imageUrl: "https://example.com/dune.jpg" };
    mocks.getItemForEditAction.mockResolvedValue({
      status: "ok",
      item: ARRIVAL,
    });
    mocks.searchItemOptionsAction.mockResolvedValue({
      status: "ok",
      options: [ARRIVAL_OPTION],
    });

    const { container } = render(
      <AdminItemCrudForm
        initialItem={initialItem}
        categories={CATEGORIES}
        imageSearchCategories={["Movies"]}
      />
    );
    fireEvent.load(container.querySelector("img")!);

    const input = document.querySelector<HTMLInputElement>(
      'input[id="selected-item"]'
    )!;
    fireEvent.change(input, { target: { value: "arrival" } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(ITEM_PICKER_DEBOUNCE_MS);
      await Promise.resolve();
    });
    await act(async () => {
      fireEvent.click(document.querySelector('[role="option"]')!);
    });

    const previewImage = container.querySelector("img")!;
    expect(previewImage.getAttribute("src")).toBe(ARRIVAL.imageUrl);
    expect(previewImage.getAttribute("loading")).toBe("eager");
    fireEvent.load(previewImage);
    expect(container.querySelector(".w-24")!.classList.contains("hidden")).toBe(
      false
    );
  });

  it("lets the administrator retry a failed item load", async () => {
    mocks.getItemForEditAction.mockReset();
    mocks.getItemForEditAction.mockResolvedValueOnce({
      status: "error",
      message: "The item could not be loaded.",
    });

    const { getByLabelText, getByText } = render(
      <AdminItemCrudForm
        categories={CATEGORIES}
        imageSearchCategories={["Movies"]}
      />
    );

    await pickDune();

    expect(getByText("The item could not be loaded.")).toBeTruthy();

    mocks.getItemForEditAction.mockResolvedValueOnce({
      status: "ok",
      item: DUNE,
    });

    await act(async () => {
      fireEvent.click(getByText("Try again"));
    });

    expect((getByLabelText("Name") as HTMLInputElement).value).toBe("Dune");
  });

  it("disables creation while no category exists", () => {
    const { getByRole } = render(
      <AdminItemCrudForm categories={[]} imageSearchCategories={[]} />
    );

    expect(
      (getByRole("button", { name: "Add item" }) as HTMLButtonElement).disabled
    ).toBe(true);
  });
});

describe("AdminItemCrudForm result message", () => {
  it("hides the created message once the user fills the form for the next item", async () => {
    mocks.manageItemAction.mockResolvedValueOnce({
      status: "success",
      message: "Item created.",
    });

    const { container, findByText, getByLabelText, queryByText } = render(
      <AdminItemCrudForm
        categories={[{ id: 1, name: "Movies" }]}
        imageSearchCategories={[]}
      />
    );

    fireEvent.change(getByLabelText("Name"), { target: { value: "Dune" } });
    fireEvent.change(getByLabelText("Category"), { target: { value: "1" } });
    fireEvent.submit(container.querySelector("form")!);

    expect(await findByText("Item created.")).toBeTruthy();

    // The form is empty again; typing the next title starts a new attempt, so
    // the result of the previous one must not stay above the buttons.
    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Dune Messiah" },
    });

    expect(queryByText("Item created.")).toBeNull();
  });
});
