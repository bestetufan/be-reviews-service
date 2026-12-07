import { cleanup, render, screen, waitFor } from "@testing-library/react";
import { StrictMode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import ResetPasswordPage from "./page";

vi.mock("@/app/actions", () => ({
  resetPasswordAction: async () => ({ status: "idle", message: "" }),
}));

afterEach(() => {
  cleanup();
  window.history.replaceState(null, "", "/");
});

describe("ResetPasswordPage", () => {
  it("keeps the token when Strict Mode runs the mount effect twice", async () => {
    window.history.replaceState(null, "", "/reset-password?token=abc123");

    const { container } = render(
      <StrictMode>
        <ResetPasswordPage />
      </StrictMode>
    );

    await waitFor(() => {
      const input = container.querySelector<HTMLInputElement>(
        'input[name="token"]'
      );
      expect(input?.value).toBe("abc123");
    });

    expect(window.location.search).toBe("");
    expect(screen.queryByText(/missing its token/i)).toBeNull();
  });
});
