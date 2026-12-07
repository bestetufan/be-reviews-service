import { act, cleanup, fireEvent, render } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { CategoryModel } from "@/types/models";
import AdminCategoryCrudForm from "./admin-category-crud-form";

const mocks = vi.hoisted(() => ({ manageCategoryAction: vi.fn() }));

vi.mock("@/app/actions", () => ({
  manageCategoryAction: mocks.manageCategoryAction,
}));

afterEach(cleanup);

beforeEach(() => {
  mocks.manageCategoryAction.mockReset();
  mocks.manageCategoryAction.mockResolvedValue({
    status: "success",
    message: "Category updated.",
  });
});

const CATEGORIES: CategoryModel[] = [
  { id: 1, name: "Books" },
  { id: 2, name: "Movies" },
];

describe("AdminCategoryCrudForm result message", () => {
  it("dismisses a result when the name or selected category changes", async () => {
    const { getByLabelText, getByRole, queryByRole } = render(
      <AdminCategoryCrudForm categories={CATEGORIES} />
    );

    fireEvent.change(getByLabelText(/existing category/i), {
      target: { value: "1" },
    });
    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Update category" }));
    });
    expect(getByRole("status").textContent).toBe("Category updated.");

    fireEvent.change(getByLabelText(/existing category/i), {
      target: { value: "2" },
    });
    expect(queryByRole("status")).toBeNull();

    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Feature films" },
    });
    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Update category" }));
    });
    expect(getByRole("status").textContent).toBe("Category updated.");

    fireEvent.change(getByLabelText("Name"), {
      target: { value: "Cinema" },
    });
    expect(queryByRole("status")).toBeNull();
  });
});
