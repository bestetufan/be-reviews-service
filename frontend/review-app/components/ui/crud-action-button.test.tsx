import { cleanup, fireEvent, render, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import CrudActionButton from "./crud-action-button";

afterEach(cleanup);

describe("CrudActionButton", () => {
  it("asks in an in-app dialog before submitting the delete intent", async () => {
    const action = vi.fn();
    const { getByRole, queryByRole } = render(
      <form action={action}>
        <CrudActionButton
          intent="delete"
          label="Delete list"
          destructive
          confirmation='Delete the "Favorites" list?'
        />
      </form>
    );

    fireEvent.click(getByRole("button", { name: "Delete list" }));

    expect(action).not.toHaveBeenCalled();
    expect(getByRole("alertdialog", { name: "Are you sure?" })).toBeTruthy();

    fireEvent.click(getByRole("button", { name: "Delete" }));

    await waitFor(() => expect(action).toHaveBeenCalledTimes(1));
    const formData = action.mock.calls[0][0] as FormData;
    expect(formData.get("intent")).toBe("delete");
    expect(queryByRole("alertdialog")).toBeNull();
  });

  it("leaves the form untouched when the dialog is cancelled", () => {
    const action = vi.fn();
    const { getByRole, queryByRole } = render(
      <form action={action}>
        <CrudActionButton
          intent="delete"
          label="Delete list"
          confirmation="Delete this list?"
        />
      </form>
    );

    fireEvent.click(getByRole("button", { name: "Delete list" }));
    fireEvent.click(getByRole("button", { name: "Cancel" }));

    expect(action).not.toHaveBeenCalled();
    expect(queryByRole("alertdialog")).toBeNull();
  });

  it("closes the dialog on Escape", () => {
    const action = vi.fn();
    const { getByRole, queryByRole } = render(
      <form action={action}>
        <CrudActionButton
          intent="delete"
          label="Delete list"
          confirmation="Delete this list?"
        />
      </form>
    );

    fireEvent.click(getByRole("button", { name: "Delete list" }));
    fireEvent.keyDown(document, { key: "Escape" });

    expect(action).not.toHaveBeenCalled();
    expect(queryByRole("alertdialog")).toBeNull();
  });
});
