import { act, cleanup, fireEvent, render, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import DeleteAccountForm from "./delete-account-form";

const mocks = vi.hoisted(() => ({
  deleteAccountAction: vi.fn(),
  signOut: vi.fn(),
}));

vi.mock("@/app/actions", () => ({
  deleteAccountAction: mocks.deleteAccountAction,
}));
vi.mock("next-auth/react", () => ({ signOut: mocks.signOut }));

afterEach(cleanup);

beforeEach(() => {
  mocks.deleteAccountAction.mockReset();
  mocks.signOut.mockReset();
});

async function submitPassword() {
  const view = render(<DeleteAccountForm />);

  fireEvent.change(view.getByLabelText("Password"), {
    target: { value: "Secret123" },
  });

  await act(async () => {
    fireEvent.click(view.getByRole("button", { name: "Delete account" }));
  });
  await act(async () => {
    fireEvent.click(view.getByRole("button", { name: "Delete my account" }));
  });

  return view;
}

describe("DeleteAccountForm", () => {
  it("shows the API message when the password is rejected", async () => {
    mocks.deleteAccountAction.mockResolvedValue({
      status: "error",
      message: "Invalid username or password.",
    });

    const view = await submitPassword();

    await waitFor(() =>
      expect(view.getByRole("alert").textContent).toBe(
        "Invalid username or password."
      )
    );
    expect(mocks.signOut).not.toHaveBeenCalled();
  });

  it("signs out after the account is deleted", async () => {
    mocks.deleteAccountAction.mockResolvedValue({
      status: "success",
      message: "Your account was deleted.",
    });

    await submitPassword();

    await waitFor(() =>
      expect(mocks.signOut).toHaveBeenCalledWith({ callbackUrl: "/" })
    );
  });
});
