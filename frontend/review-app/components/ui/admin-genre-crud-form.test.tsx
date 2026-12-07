import { act, cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { GenreManagementModel } from "@/types/models";
import AdminGenreCrudForm from "./admin-genre-crud-form";

const mocks = vi.hoisted(() => ({ manageGenreAction: vi.fn() }));

vi.mock("@/app/actions", () => ({
  manageGenreAction: mocks.manageGenreAction,
}));

afterEach(cleanup);

beforeEach(() => {
  mocks.manageGenreAction.mockReset();
  mocks.manageGenreAction.mockResolvedValue({
    status: "success",
    message: "Genre updated.",
  });
});

const GENRES: GenreManagementModel[] = [
  { id: 1, name: "Drama", itemCount: 2 },
  { id: 2, name: "Unused", itemCount: 0 },
];

describe("AdminGenreCrudForm", () => {
  it("lists genre usage and supports creating one", async () => {
    const { getByLabelText, getByRole } = render(
      <AdminGenreCrudForm genres={GENRES} />
    );

    expect(getByRole("option", { name: "Drama (2 items)" })).toBeTruthy();
    fireEvent.change(getByLabelText(/existing genre/i), {
      target: { value: "" },
    });
    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Fantasy" },
    });

    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Add genre" }));
    });

    expect(mocks.manageGenreAction).toHaveBeenCalledTimes(1);
    const submitted = mocks.manageGenreAction.mock.calls[0][1] as FormData;
    expect(submitted.get("intent")).toBe("create");
    expect(submitted.get("name")).toBe("Fantasy");
  });

  it("confirms deletion of an unused selected genre", async () => {
    const { getByLabelText, getByRole } = render(
      <AdminGenreCrudForm genres={GENRES} />
    );
    fireEvent.change(getByLabelText(/existing genre/i), {
      target: { value: "2" },
    });

    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Delete genre" }));
    });

    expect(getByRole("alertdialog")).toBeTruthy();
    await act(async () => {
      fireEvent.click(getByRole("alertdialog").querySelector("button:last-child")!);
    });

    expect(mocks.manageGenreAction).toHaveBeenCalledTimes(1);
    const submitted = mocks.manageGenreAction.mock.calls[0][1] as FormData;
    expect(submitted.get("intent")).toBe("delete");
    expect(submitted.get("genreId")).toBe("2");
  });

  it("dismisses a result when the name or selected genre changes", async () => {
    const { getByLabelText, getByRole, queryByRole } = render(
      <AdminGenreCrudForm genres={GENRES} />
    );

    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Fantasy" },
    });
    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Add genre" }));
    });
    expect(getByRole("status").textContent).toBe("Genre updated.");

    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Science fiction" },
    });
    expect(queryByRole("status")).toBeNull();

    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Add genre" }));
    });
    expect(getByRole("status").textContent).toBe("Genre updated.");

    fireEvent.change(getByLabelText(/existing genre/i), {
      target: { value: "2" },
    });
    expect(queryByRole("status")).toBeNull();
  });
});
