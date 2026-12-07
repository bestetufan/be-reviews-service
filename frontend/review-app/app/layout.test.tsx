import { beforeEach, describe, expect, it, vi } from "vitest";
import type { ReactElement } from "react";

const mocks = vi.hoisted(() => ({
  getServerSession: vi.fn(),
  getMyProfile: vi.fn(),
  ApiError: class extends Error {
    readonly status: number;

    constructor(status: number) {
      super("API error");
      this.status = status;
    }
  },
}));

vi.mock("./globals.css", () => ({}));
vi.mock("next/font/google", () => ({
  Inter: () => ({ className: "test-font" }),
}));
vi.mock("next-auth", () => ({
  getServerSession: mocks.getServerSession,
}));
vi.mock("next/navigation", () => ({
  unstable_rethrow: vi.fn(),
}));
vi.mock("@/lib/auth", () => ({ authOptions: {} }));
vi.mock("@/lib/backend", () => ({
  ApiError: mocks.ApiError,
  getMyProfile: mocks.getMyProfile,
}));
vi.mock("@/components/providers/refresh-on-focus", () => ({
  default: () => null,
}));
vi.mock("@/components/providers/session-guard", () => ({
  default: () => null,
}));
vi.mock("@/components/providers/session-wrapper-provider", () => ({
  default: () => null,
}));
vi.mock("@/components/providers/theme-provider", () => ({
  ThemeProvider: () => null,
}));
vi.mock("@/components/ui/site-footer", () => ({
  default: () => null,
}));
vi.mock("@/components/ui/site-header", () => ({
  default: () => null,
}));

import RootLayout from "@/app/layout";

beforeEach(() => {
  mocks.getServerSession.mockReset();
  mocks.getMyProfile.mockReset();
});

describe("RootLayout", () => {
  it("renders a signed-out session without querying the profile after refresh fails", async () => {
    mocks.getServerSession.mockResolvedValue({
      user: { id: 1, name: "user", email: "user@example.com", role: "User" },
      error: "RefreshAccessTokenError",
    });

    const layout = (await RootLayout({ children: null })) as ReactElement<{
      children: ReactElement<{ children: ReactElement }>;
    }>;
    const body = layout.props.children;
    const themeProvider = body.props.children as ReactElement<{
      children: ReactElement;
    }>;
    const sessionProvider = themeProvider.props.children as ReactElement<{
      session: unknown;
    }>;

    expect(mocks.getMyProfile).not.toHaveBeenCalled();
    expect(sessionProvider.props.session).toBeNull();
  });

  it("treats a profile 401 as signed out instead of redirecting again", async () => {
    mocks.getServerSession.mockResolvedValue({
      user: { id: 1, name: "user", email: "user@example.com", role: "User" },
    });
    mocks.getMyProfile.mockRejectedValue(new mocks.ApiError(401));

    const layout = (await RootLayout({ children: null })) as ReactElement<{
      children: ReactElement<{ children: ReactElement }>;
    }>;
    const body = layout.props.children;
    const themeProvider = body.props.children as ReactElement<{
      children: ReactElement;
    }>;
    const sessionProvider = themeProvider.props.children as ReactElement<{
      session: unknown;
    }>;

    expect(mocks.getMyProfile).toHaveBeenCalledWith({
      allowUnauthorized: true,
    });
    expect(sessionProvider.props.session).toBeNull();
  });
});
