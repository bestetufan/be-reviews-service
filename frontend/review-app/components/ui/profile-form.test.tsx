import { cleanup, fireEvent, render, waitFor } from "@testing-library/react";
import { afterEach, describe, expect, it, vi } from "vitest";

import ProfileForm from "./profile-form";

const mocks = vi.hoisted(() => ({
  removeProfilePhotoAction: vi.fn(),
  saveProfilePhotoAction: vi.fn(),
}));

vi.mock("next/navigation", () => ({
  useRouter: () => ({ refresh: vi.fn() }),
}));
vi.mock("@/app/actions", () => ({
  removeProfilePhotoAction: mocks.removeProfilePhotoAction,
  saveProfilePhotoAction: mocks.saveProfilePhotoAction,
}));

afterEach(() => {
  cleanup();
  vi.unstubAllGlobals();
  mocks.removeProfilePhotoAction.mockReset();
  mocks.saveProfilePhotoAction.mockReset();
});

describe("ProfileForm", () => {
  it("opens upload and remove options from the edit icon", () => {
    const { getByRole, queryByRole } = render(
      <ProfileForm imageUrl="https://example.com/current.jpg" username="demo" />
    );

    fireEvent.click(getByRole("button", { name: "Edit profile photo" }));

    expect(getByRole("menuitem", { name: "Upload a photo" })).toBeTruthy();
    expect(getByRole("menuitem", { name: "Remove photo" })).toBeTruthy();
    expect(queryByRole("dialog")).toBeNull();
  });

  it("shows a centered preview dialog after choosing a valid photo", () => {
    vi.stubGlobal("URL", {
      createObjectURL: vi.fn(() => "blob:profile-preview"),
      revokeObjectURL: vi.fn(),
    });
    const { getByLabelText, getByRole } = render(
      <ProfileForm imageUrl="" username="demo" />
    );
    const file = new File(["image"], "profile.png", { type: "image/png" });

    fireEvent.change(getByLabelText("Choose a profile photo"), {
      target: { files: [file] },
    });

    expect(getByRole("dialog", { name: "Preview profile photo" })).toBeTruthy();
    expect(
      getByRole("img", { name: "Selected profile photo preview" }).getAttribute(
        "src"
      )
    ).toBe("blob:profile-preview");
    expect(
      getByRole("button", { name: "Set new profile photo" }).getAttribute(
        "type"
      )
    ).toBe("button");
  });

  it("sets the selected photo from the preview dialog", async () => {
    vi.stubGlobal("URL", {
      createObjectURL: vi.fn(() => "blob:profile-preview"),
      revokeObjectURL: vi.fn(),
    });
    mocks.saveProfilePhotoAction.mockResolvedValue({
      status: "success",
      message: "Profile photo updated.",
    });
    const { getByLabelText, getByRole, queryByRole } = render(
      <ProfileForm imageUrl="" username="demo" />
    );
    const file = new File(["image"], "profile.png", { type: "image/png" });

    fireEvent.change(getByLabelText("Choose a profile photo"), {
      target: { files: [file] },
    });
    fireEvent.click(getByRole("button", { name: "Set new profile photo" }));

    await waitFor(() => expect(mocks.saveProfilePhotoAction).toHaveBeenCalled());
    const submitted = mocks.saveProfilePhotoAction.mock.calls[0][1] as FormData;
    expect(submitted.get("file")).toEqual(file);
    await waitFor(() => expect(queryByRole("dialog")).toBeNull());
  });

  it("does not render a URL entry field", () => {
    const { queryByRole } = render(
      <ProfileForm
        imageUrl="https://example.com/current.jpg"
        username="demo"
      />
    );

    expect(queryByRole("textbox")).toBeNull();
  });

  it("left-aligns the heading and matches the avatar width to its text", () => {
    const { getByRole } = render(
      <ProfileForm
        imageUrl="https://example.com/current.jpg"
        username="demo"
      />
    );

    const heading = getByRole("heading", { name: "Profile photo" });
    expect(heading.parentElement?.className).toContain("text-left");
    expect(heading.parentElement?.className).toContain("w-64");
    expect(getByRole("img", { name: "demo's profile" }).className).toContain(
      "size-64"
    );
  });
});
