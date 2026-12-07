import { beforeEach, describe, expect, it, vi } from "vitest";

import { idleFormState } from "@/lib/form-state";

const mocks = vi.hoisted(() => ({
  backend: vi.fn(),
  uploadProfileImage: vi.fn(),
  currentUser: vi.fn(),
  revalidatePath: vi.fn(),
  redirect: vi.fn(),
}));

vi.mock("@/lib/backend", () => ({
  ApiError: class ApiError extends Error {
    readonly status: number;
    readonly retryAfterSeconds?: number;

    constructor(message: string, status: number, retryAfterSeconds?: number) {
      super(message);
      this.name = "ApiError";
      this.status = status;
      this.retryAfterSeconds = retryAfterSeconds;
    }
  },
  backend: mocks.backend,
  uploadProfileImage: mocks.uploadProfileImage,
  currentUser: mocks.currentUser,
  searchItemImages: vi.fn(),
}));
vi.mock("next/cache", () => ({ revalidatePath: mocks.revalidatePath }));
vi.mock("next/navigation", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("next/navigation")>();
  return { ...actual, redirect: mocks.redirect };
});

import {
  changeUsernameAction,
  deleteAccountAction,
  deleteUserAction,
  login,
  manageGenreAction,
  manageItemAction,
  register,
  requestPasswordResetAction,
  removeProfilePhotoAction,
  resendVerificationAction,
  resetPasswordAction,
  saveProfilePhotoAction,
  verifyEmailAction,
} from "@/app/actions";

const jpegBytes = new Uint8Array([0xff, 0xd8, 0xff, 0xe0, 0x00, 0x10]);

function jpegFile() {
  return new File([jpegBytes], "photo.jpg", { type: "image/jpeg" });
}

beforeEach(() => {
  mocks.backend.mockReset();
  mocks.uploadProfileImage.mockReset();
  mocks.revalidatePath.mockReset();
  mocks.redirect.mockReset();
  vi.unstubAllGlobals();
});

describe("saveProfilePhotoAction", () => {
  it("uploads a chosen file without sending a URL to the API", async () => {
    const file = jpegFile();
    const formData = new FormData();
    formData.set("file", file);

    const result = await saveProfilePhotoAction(idleFormState, formData);

    expect(mocks.uploadProfileImage).toHaveBeenCalledTimes(1);
    const sent = mocks.uploadProfileImage.mock.calls[0][0] as FormData;
    expect(sent.get("file")).toBe(file);
    expect(mocks.backend).not.toHaveBeenCalled();
    expect(mocks.revalidatePath).toHaveBeenCalledWith("/preferences");
    expect(result).toMatchObject({ status: "success" });
  });

  it("does not allow setting a photo without uploading a file", async () => {
    const formData = new FormData();
    formData.set("imageUrl", "https://example.com/photo.jpg");

    const result = await saveProfilePhotoAction(idleFormState, formData);

    expect(mocks.uploadProfileImage).not.toHaveBeenCalled();
    expect(mocks.backend).not.toHaveBeenCalled();
    expect(result).toMatchObject({
      status: "error",
      message: "Choose an image to upload.",
    });
  });

  it("rejects an unsupported file before calling the API", async () => {
    const formData = new FormData();
    formData.set(
      "file",
      new File([jpegBytes], "photo.gif", { type: "image/gif" })
    );

    const result = await saveProfilePhotoAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "Choose a JPEG, PNG or WebP image.",
    });
    expect(mocks.uploadProfileImage).not.toHaveBeenCalled();
    expect(mocks.backend).not.toHaveBeenCalled();
  });
});

describe("removeProfilePhotoAction", () => {
  it("removes the current photo through the dedicated API action", async () => {
    mocks.backend.mockResolvedValue(undefined);
    const result = await removeProfilePhotoAction();

    expect(mocks.backend).toHaveBeenCalledWith(
      "/users/me/image",
      { method: "DELETE" },
      { auth: true, context: "action" }
    );
    expect(mocks.revalidatePath).toHaveBeenCalledWith("/preferences");
    expect(result).toMatchObject({ status: "success" });
  });
});

describe("requestPasswordResetAction", () => {
  it("asks the API and answers the same way for every address", async () => {
    mocks.backend.mockResolvedValue(undefined);
    const formData = new FormData();
    formData.set("email", "  someone@example.com  ");

    const result = await requestPasswordResetAction(idleFormState, formData);

    expect(mocks.backend).toHaveBeenCalledWith("/auth/forgot-password", {
      method: "POST",
      body: JSON.stringify({ email: "someone@example.com" }),
    }, { auth: false });
    expect(result).toMatchObject({
      status: "success",
      message:
        "If an account exists for that email address, a reset link has been sent.",
    });
  });

  it("rejects a malformed address before calling the API", async () => {
    const formData = new FormData();
    formData.set("email", "not-an-email");

    const result = await requestPasswordResetAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "Enter a valid email address.",
    });
    expect(mocks.backend).not.toHaveBeenCalled();
  });

  it("keeps an anonymous 401 as a form error", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(new ApiError("Invalid request.", 401));
    const formData = new FormData();
    formData.set("email", "someone@example.com");

    const result = await requestPasswordResetAction(idleFormState, formData);

    expect(result).toMatchObject({ status: "error", message: "Invalid request." });
    expect(mocks.redirect).not.toHaveBeenCalled();
    expect(mocks.backend).toHaveBeenCalledWith(
      "/auth/forgot-password",
      expect.any(Object),
      { auth: false }
    );
  });

  it("preserves the prior form error behavior for a server error", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(new ApiError("The server is unavailable.", 500));
    const formData = new FormData();
    formData.set("email", "someone@example.com");

    const result = await requestPasswordResetAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "The server is unavailable.",
    });
    expect(mocks.redirect).not.toHaveBeenCalled();
  });

  it("rethrows Next redirects instead of converting them into form errors", async () => {
    const redirectError = Object.assign(new Error("redirect"), {
      digest: "NEXT_REDIRECT;push;/login?reason=expired;307;",
    });
    mocks.backend.mockRejectedValue(redirectError);
    const formData = new FormData();
    formData.set("email", "someone@example.com");

    await expect(
      requestPasswordResetAction(idleFormState, formData)
    ).rejects.toBe(redirectError);
  });
});

describe("rate-limited credential actions", () => {
  it.each([
    {
      action: "password reset",
      run: requestPasswordResetAction,
      field: "email",
      value: "someone@example.com",
      message:
        "Too many reset attempts. Please wait a few minutes and try again.",
      retryAfterSeconds: 120,
    },
    {
      action: "email confirmation",
      run: verifyEmailAction,
      field: "token",
      value: "token-from-the-link",
      message: "Too many attempts. Please wait a few minutes and try again.",
      retryAfterSeconds: 45,
    },
    {
      action: "activation resend",
      run: resendVerificationAction,
      field: "email",
      value: "someone@example.com",
      message: "Too many attempts. Please wait a few minutes and try again.",
      retryAfterSeconds: 60,
    },
  ])(
    "carries the retry window for $action",
    async ({ run, field, value, message, retryAfterSeconds }) => {
      const { ApiError } = await import("@/lib/backend");
      mocks.backend.mockRejectedValue(new ApiError("", 429, retryAfterSeconds));
      const formData = new FormData();
      formData.set(field, value);

      const result = await run(idleFormState, formData);

      expect(result).toMatchObject({
        status: "error",
        message,
        retryAfterSeconds,
      });
    }
  );
});

describe("register", () => {
  it("creates the account anonymously", async () => {
    mocks.backend.mockResolvedValue(undefined);

    const result = await register({
      email: "someone@example.com",
      password: "Replacement123!",
    });

    expect(mocks.backend).toHaveBeenCalledWith(
      "/users/register",
      {
        method: "POST",
        body: JSON.stringify({
          email: "someone@example.com",
          password: "Replacement123!",
        }),
      },
      { auth: false, context: "action" }
    );
    expect(result).toMatchObject({ status: "success" });
  });

  it("carries the retry window when sign-up is rate-limited", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(new ApiError("", 429, 300));

    const result = await register({
      email: "someone@example.com",
      password: "Replacement123!",
    });

    expect(result).toMatchObject({
      status: "error",
      message:
        "Too many sign-up attempts. Please wait a few minutes and try again.",
      retryAfterSeconds: 300,
    });
  });

  it("shows the API message for a duplicate address", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(
      new ApiError("This email address is already in use.", 409)
    );

    const result = await register({
      email: "someone@example.com",
      password: "Replacement123!",
    });

    expect(result).toMatchObject({
      status: "error",
      message: "This email address is already in use.",
    });
  });
});

describe("login", () => {
  it("keeps an invalid-credentials 401 as a login error", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify({ detail: "Invalid email or password." }), {
          status: 401,
          headers: { "Content-Type": "application/json" },
        })
      )
    );

    await expect(
      login({ email: "someone@example.com", password: "wrong" })
    ).rejects.toThrow("Invalid email or password.");
    expect(mocks.redirect).not.toHaveBeenCalled();
  });
});

describe("changeUsernameAction", () => {
  it("sends the new handle and revalidates the layout", async () => {
    mocks.backend.mockResolvedValue({ username: "new_name" });
    const formData = new FormData();
    formData.set("username", "new_name");

    const result = await changeUsernameAction(idleFormState, formData);

    expect(mocks.backend).toHaveBeenCalledWith(
      "/users/me/username",
      expect.objectContaining({ method: "PATCH" }),
      { auth: true, context: "action" }
    );
    expect(result).toEqual({
      status: "success",
      message: "Your username is now new_name.",
    });
    expect(mocks.revalidatePath).toHaveBeenCalledWith("/", "layout");
  });

  it("shows the API message when the handle is taken", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(
      new ApiError("This username is already taken.", 409)
    );
    const formData = new FormData();
    formData.set("username", "taken");

    const result = await changeUsernameAction(idleFormState, formData);

    expect(result).toEqual({
      status: "error",
      message: "This username is already taken.",
    });
  });
});

describe("resetPasswordAction", () => {
  it("sends the token and the new password", async () => {
    mocks.backend.mockResolvedValue(undefined);
    const formData = new FormData();
    formData.set("token", "token-from-the-link");
    formData.set("newPassword", "Replacement123!");
    formData.set("confirmPassword", "Replacement123!");

    const result = await resetPasswordAction(idleFormState, formData);

    expect(mocks.backend).toHaveBeenCalledWith("/auth/reset-password", {
      method: "POST",
      body: JSON.stringify({
        token: "token-from-the-link",
        newPassword: "Replacement123!",
      }),
    }, { auth: false });
    expect(result).toMatchObject({
      status: "success",
      message: "Your password was changed. Sign in with the new one.",
    });
  });

  it("rejects a missing token without calling the API", async () => {
    const formData = new FormData();
    formData.set("newPassword", "Replacement123!");
    formData.set("confirmPassword", "Replacement123!");

    const result = await resetPasswordAction(idleFormState, formData);

    expect(result).toMatchObject({ status: "error" });
    expect(mocks.backend).not.toHaveBeenCalled();
  });

  it("rejects a password below the policy without calling the API", async () => {
    const formData = new FormData();
    formData.set("token", "token-from-the-link");
    formData.set("newPassword", "short");
    formData.set("confirmPassword", "short");

    const result = await resetPasswordAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "Passwords need at least 8 characters.",
    });
    expect(mocks.backend).not.toHaveBeenCalled();
  });

  it("rejects a confirmation that does not match", async () => {
    const formData = new FormData();
    formData.set("token", "token-from-the-link");
    formData.set("newPassword", "Replacement123!");
    formData.set("confirmPassword", "Replacement456!");

    const result = await resetPasswordAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "The two passwords do not match.",
    });
    expect(mocks.backend).not.toHaveBeenCalled();
  });

  it("shows the API message for an expired or used link", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(
      new ApiError("The password reset link is invalid or has expired.", 400)
    );
    const formData = new FormData();
    formData.set("token", "token-from-the-link");
    formData.set("newPassword", "Replacement123!");
    formData.set("confirmPassword", "Replacement123!");

    const result = await resetPasswordAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "The password reset link is invalid or has expired.",
    });
    expect(mocks.redirect).not.toHaveBeenCalled();
  });
});

describe("manageItemAction genres", () => {
  function itemForm(genres: string[]): FormData {
    const formData = new FormData();
    formData.set("intent", "create");
    formData.set("name", "Dune");
    formData.set("categoryId", "1");
    for (const genre of genres) {
      formData.append("genres", genre);
    }
    return formData;
  }

  it("submits each chip as its own genre and collapses duplicates", async () => {
    mocks.backend.mockResolvedValue({ id: 7 });

    const result = await manageItemAction(
      idleFormState,
      itemForm([" Sci-Fi ", "sci-fi", "Drama"])
    );

    expect(result).toMatchObject({ status: "success" });

    const body = JSON.parse(mocks.backend.mock.calls[0][1].body);
    expect(body.genres).toEqual(["Sci-Fi", "Drama"]);
  });

  describe("manageGenreAction", () => {
    it("creates a trimmed genre and revalidates the item form catalogue", async () => {
      mocks.backend.mockResolvedValue({ id: 8, name: "Sci-Fi", itemCount: 0 });
      const formData = new FormData();
      formData.set("intent", "create");
      formData.set("name", "  Sci-Fi  ");

      const result = await manageGenreAction(idleFormState, formData);

      expect(result).toMatchObject({ status: "success" });
      expect(mocks.backend).toHaveBeenCalledWith(
        "/genres",
        { method: "POST", body: JSON.stringify({ name: "Sci-Fi" }) },
        { auth: true, context: "action" }
      );
      expect(mocks.revalidatePath).toHaveBeenCalledWith("/admin/genres");
      expect(mocks.revalidatePath).toHaveBeenCalledWith("/admin/items");
    });

    it("deletes the selected unused genre", async () => {
      const formData = new FormData();
      formData.set("intent", "delete");
      formData.set("genreId", "8");

      const result = await manageGenreAction(idleFormState, formData);

      expect(result).toMatchObject({ status: "success" });
      expect(mocks.backend).toHaveBeenCalledWith(
        "/genres/8",
        { method: "DELETE" },
        { auth: true, context: "action" }
      );
    });
  });

  it("refuses a separator inside one genre without calling the API", async () => {
    const result = await manageItemAction(
      idleFormState,
      itemForm(["Sci-Fi, Drama"])
    );

    expect(result).toMatchObject({
      status: "error",
      message: expect.stringMatching(/one genre at a time/i),
    });
    expect(mocks.backend).not.toHaveBeenCalled();
  });
});

describe("deleteAccountAction", () => {
  it("shows the API message when the current password is rejected", async () => {
    const { ApiError } = await import("@/lib/backend");
    mocks.backend.mockRejectedValue(
      new ApiError("Invalid username or password.", 401)
    );
    const formData = new FormData();
    formData.set("password", "wrong-password");

    const result = await deleteAccountAction(idleFormState, formData);

    expect(result).toMatchObject({
      status: "error",
      message: "Invalid username or password.",
    });
    expect(mocks.redirect).not.toHaveBeenCalled();
  });

  it("deletes the account with the password and keeps the 401 as a form error", async () => {
    mocks.backend.mockResolvedValue(undefined);
    const formData = new FormData();
    formData.set("password", "Secret123");

    const result = await deleteAccountAction(idleFormState, formData);

    expect(mocks.backend).toHaveBeenCalledWith(
      "/users/me",
      {
        method: "DELETE",
        body: JSON.stringify({ password: "Secret123" }),
      },
      { auth: true, context: "action", allowUnauthorized: true }
    );
    expect(result).toMatchObject({
      status: "success",
      message: "Your account was deleted.",
    });
  });
});

describe("deleteUserAction", () => {
  it("refreshes the list and returns to the previous page when it is empty", async () => {
    mocks.backend
      .mockResolvedValueOnce(undefined)
      .mockResolvedValueOnce({
        items: [],
        totalCount: 20,
        page: 2,
        pageSize: 20,
      });

    const formData = new FormData();
    formData.set("userId", "7");
    formData.set("page", "2");
    formData.set("q", "alice");

    await deleteUserAction(idleFormState, formData);

    expect(mocks.backend).toHaveBeenNthCalledWith(
      1,
      "/users/7",
      { method: "DELETE" },
      { auth: true, context: "action" }
    );
    expect(mocks.revalidatePath).toHaveBeenCalledWith("/admin/users");
    expect(mocks.redirect).toHaveBeenCalledWith("/admin/users?q=alice");
  });

  it("keeps the page when the deletion leaves rows behind", async () => {
    mocks.backend
      .mockResolvedValueOnce(undefined)
      .mockResolvedValueOnce({
        items: [{ id: 8 }],
        totalCount: 21,
        page: 2,
        pageSize: 20,
      });

    const formData = new FormData();
    formData.set("userId", "7");
    formData.set("page", "2");

    const result = await deleteUserAction(idleFormState, formData);

    expect(mocks.redirect).not.toHaveBeenCalled();
    expect(result).toMatchObject({ status: "success" });
  });
});
