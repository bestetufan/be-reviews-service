import { act, cleanup, fireEvent, render, waitFor } from "@testing-library/react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";

import type { UserModel } from "@/types/models";
import AdminUserRow from "./admin-user-row";

const mocks = vi.hoisted(() => ({
  updateUserRoleAction: vi.fn(),
  deleteUserAction: vi.fn(),
  refresh: vi.fn(),
}));

vi.mock("@/app/actions", () => ({
  updateUserRoleAction: mocks.updateUserRoleAction,
  deleteUserAction: mocks.deleteUserAction,
}));
vi.mock("next/navigation", () => ({
  useRouter: () => ({ refresh: mocks.refresh }),
}));

const USER: UserModel = {
  id: 7,
  username: "alice",
  email: "alice@example.com",
  role: "User",
  createdAt: "2026-12-01T00:00:00+00:00",
};

afterEach(cleanup);

beforeEach(() => {
  mocks.updateUserRoleAction.mockReset();
  mocks.updateUserRoleAction.mockResolvedValue({
    status: "success",
    message: "Saved.",
  });
  mocks.deleteUserAction.mockReset();
  mocks.deleteUserAction.mockResolvedValue({
    status: "success",
    message: "Account deleted.",
  });
  mocks.refresh.mockReset();
});

describe("AdminUserRow", () => {
  it("only enables Save after the role changes", () => {
    const { getByLabelText, getByRole } = render(
      <AdminUserRow user={USER} isSelf={false} />
    );

    const save = getByRole("button", { name: "Save" }) as HTMLButtonElement;
    expect(save.disabled).toBe(true);

    fireEvent.change(getByLabelText("Role for alice"), {
      target: { value: "Admin" },
    });
    expect(save.disabled).toBe(false);

    fireEvent.change(getByLabelText("Role for alice"), {
      target: { value: "User" },
    });
    expect(save.disabled).toBe(true);
  });

  it("locks the role picker and hides deletion on your own row", () => {
    const { getByLabelText, getByText, queryByRole } = render(
      <AdminUserRow user={USER} isSelf />
    );

    expect((getByLabelText("Role for alice") as HTMLSelectElement).disabled).toBe(
      true
    );
    expect(queryByRole("button", { name: "Save" })).toBeNull();
    expect(queryByRole("button", { name: "Delete" })).toBeNull();
    expect(getByText("you")).toBeTruthy();
  });

  it("deletes another account after confirmation and refreshes the list", async () => {
    const { getByRole } = render(
      <AdminUserRow user={USER} isSelf={false} page={2} search="alice" />
    );

    fireEvent.click(getByRole("button", { name: "Delete" }));

    const dialog = getByRole("alertdialog", { name: "Delete alice?" });
    expect(dialog.textContent).toContain("alice@example.com");

    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Delete account" }));
    });

    await waitFor(() =>
      expect(mocks.deleteUserAction).toHaveBeenCalledTimes(1)
    );

    const formData = mocks.deleteUserAction.mock.calls[0][1] as FormData;
    expect(formData.get("userId")).toBe("7");
    expect(formData.get("page")).toBe("2");
    expect(formData.get("q")).toBe("alice");
    expect(mocks.refresh).toHaveBeenCalled();
  });

  it("keeps the saved role selected, refreshes the row, and dismisses its result on change", async () => {
    const { getByLabelText, getByRole, queryByRole, rerender } = render(
      <AdminUserRow user={USER} isSelf={false} />
    );
    const role = getByLabelText("Role for alice") as HTMLSelectElement;

    fireEvent.change(role, { target: { value: "Admin" } });
    await act(async () => {
      fireEvent.click(getByRole("button", { name: "Save" }));
    });

    expect(role.value).toBe("Admin");
    expect(getByRole("status").textContent).toBe("Saved.");
    expect((getByRole("button", { name: "Save" }) as HTMLButtonElement).disabled)
      .toBe(true);
    expect(mocks.refresh).toHaveBeenCalled();
    expect(mocks.updateUserRoleAction).toHaveBeenCalledTimes(1);
    expect(
      (mocks.updateUserRoleAction.mock.calls[0][1] as FormData).get("role")
    ).toBe("Admin");

    fireEvent.change(role, { target: { value: "User" } });
    expect(queryByRole("status")).toBeNull();

    rerender(<AdminUserRow user={{ ...USER, role: "Admin" }} isSelf={false} />);
    await waitFor(() => expect(role.value).toBe("Admin"));
  });
});
