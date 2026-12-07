import { cleanup, render, screen, waitFor } from "@testing-library/react";
import { StrictMode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";

import VerifyEmailPage from "./page";

vi.mock("@/app/actions", () => ({
  verifyEmailAction: async () => ({ status: "idle", message: "" }),
  resendVerificationAction: async () => ({ status: "idle", message: "" }),
}));

afterEach(() => {
  cleanup();
  window.history.replaceState(null, "", "/");
});

describe("VerifyEmailPage", () => {
  it("keeps the token when Strict Mode runs the mount effect twice", async () => {
    window.history.replaceState(null, "", "/verify-email?token=abc123");

    const { container } = render(
      <StrictMode>
        <VerifyEmailPage />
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

  it("offers a new activation link when the token is missing", async () => {
    render(<VerifyEmailPage />);

    expect(
      await screen.findByText(/missing its token/i)
    ).toBeTruthy();
    expect(screen.getByRole("button", { name: /send a new activation link/i }))
      .toBeTruthy();
  });
});
