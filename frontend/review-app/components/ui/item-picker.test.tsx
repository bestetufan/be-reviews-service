import { act, cleanup, fireEvent, render } from "@testing-library/react";
import { useState } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { ItemOptionSearchResult } from "@/app/actions";
import { ITEM_PICKER_DEBOUNCE_MS } from "@/lib/item-picker";
import type { ItemOptionModel } from "@/types/models";
import ItemPicker from "./item-picker";

const mocks = vi.hoisted(() => ({
  searchItemOptionsAction: vi.fn(),
}));

vi.mock("@/app/actions", () => ({
  searchItemOptionsAction: mocks.searchItemOptionsAction,
}));

afterEach(() => {
  cleanup();
  vi.useRealTimers();
});

beforeEach(() => {
  mocks.searchItemOptionsAction.mockReset();
  mocks.searchItemOptionsAction.mockResolvedValue({
    status: "ok",
    options: [],
  });
  vi.useFakeTimers();
});

const DUNE: ItemOptionModel = {
  id: 7,
  name: "Dune",
  categoryName: "Movies",
};

const DUPLICATE: ItemOptionModel = {
  id: 99,
  name: "Dup",
  categoryName: "Movies",
};

function Harness({ initial = null }: { initial?: ItemOptionModel | null }) {
  const [selected, setSelected] = useState<ItemOptionModel | null>(initial);

  return (
    <>
      <ItemPicker
        id="item"
        selected={selected}
        onSelect={setSelected}
        onClear={() => setSelected(null)}
      />
      <output data-testid="selected">{selected ? String(selected.id) : ""}</output>
    </>
  );
}

async function type(input: HTMLElement, value: string) {
  fireEvent.change(input, { target: { value } });
  await act(async () => {
    await vi.advanceTimersByTimeAsync(ITEM_PICKER_DEBOUNCE_MS);
    await Promise.resolve();
  });
}

function deferred() {
  let resolve!: (value: ItemOptionSearchResult) => void;
  const promise = new Promise<ItemOptionSearchResult>((done) => {
    resolve = done;
  });

  return { promise, resolve };
}

describe("ItemPicker", () => {
  it("loads nothing before the user types", () => {
    render(<Harness />);

    expect(mocks.searchItemOptionsAction).not.toHaveBeenCalled();
  });

  it("searches only after two characters and the debounce", async () => {
    const { getByRole } = render(<Harness />);
    const input = getByRole("combobox");

    await type(input, "d");
    expect(mocks.searchItemOptionsAction).not.toHaveBeenCalled();

    fireEvent.change(input, { target: { value: "du" } });
    await act(async () => {
      await vi.advanceTimersByTimeAsync(ITEM_PICKER_DEBOUNCE_MS - 1);
    });
    expect(mocks.searchItemOptionsAction).not.toHaveBeenCalled();

    await act(async () => {
      await vi.advanceTimersByTimeAsync(1);
    });
    expect(mocks.searchItemOptionsAction).toHaveBeenCalledWith("du");
  });

  it("labels a result as the title and the category and hands back the id", async () => {
    mocks.searchItemOptionsAction.mockResolvedValue({
      status: "ok",
      options: [DUNE],
    });

    const { getByRole, getByLabelText, getByTestId } = render(<Harness />);

    await type(getByRole("combobox"), "dune");

    expect(getByRole("option").textContent).toBe("Dune — Movies");

    await act(async () => {
      fireEvent.click(getByRole("option"));
    });

    expect(getByTestId("selected").textContent).toBe("7");
    expect(getByLabelText("Clear Dune")).toBeTruthy();
  });

  it("drops a response that arrives after a newer one", async () => {
    const older = deferred();
    const newer = deferred();
    mocks.searchItemOptionsAction
      .mockReturnValueOnce(older.promise)
      .mockReturnValueOnce(newer.promise);

    const { getByRole, getAllByRole } = render(<Harness />);
    const input = getByRole("combobox");

    await type(input, "du");
    await type(input, "dun");

    await act(async () => {
      newer.resolve({ status: "ok", options: [DUNE] });
      await newer.promise;
    });

    await act(async () => {
      older.resolve({ status: "ok", options: [DUPLICATE] });
      await older.promise;
    });

    // The slow answer for "du" belongs to a term the user already left.
    const options = getAllByRole("option");
    expect(options).toHaveLength(1);
    expect(options[0].textContent).toBe("Dune — Movies");
  });

  it("offers a retry after a failed search", async () => {
    mocks.searchItemOptionsAction
      .mockResolvedValueOnce({
        status: "error",
        message: "The item search could not be completed.",
      })
      .mockResolvedValueOnce({ status: "ok", options: [DUNE] });

    const { getByRole, getByText } = render(<Harness />);

    await type(getByRole("combobox"), "dune");

    expect(getByText("The item search could not be completed.")).toBeTruthy();

    // The retry runs the same term again instead of asking for a new one.
    await act(async () => {
      fireEvent.click(getByText("Try again"));
      await vi.advanceTimersByTimeAsync(ITEM_PICKER_DEBOUNCE_MS);
      await Promise.resolve();
    });

    expect(getByRole("option").textContent).toBe("Dune — Movies");
  });

  it("says so when nothing matches", async () => {
    const { getByRole, getByText } = render(<Harness />);

    await type(getByRole("combobox"), "zzz");

    expect(getByText(/No items match/)).toBeTruthy();
  });

  it("clears the selection", () => {
    const { getByLabelText, getByTestId } = render(<Harness initial={DUNE} />);

    fireEvent.click(getByLabelText("Clear Dune"));

    expect(getByTestId("selected").textContent).toBe("");
  });
});
