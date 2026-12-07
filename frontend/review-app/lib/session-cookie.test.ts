import { beforeEach, describe, expect, it, vi } from "vitest";

const mocks = vi.hoisted(() => ({
  cookies: vi.fn(),
  headers: vi.fn(),
  getToken: vi.fn(),
  encode: vi.fn(),
}));

vi.mock("next/headers", () => ({
  cookies: mocks.cookies,
  headers: mocks.headers,
}));
vi.mock("next-auth/jwt", () => ({
  getToken: mocks.getToken,
  encode: mocks.encode,
}));

import { clearAuthCookies, refreshSessionCookie } from "@/lib/session-cookie";

const cookieStore = {
  getAll: vi.fn(),
  delete: vi.fn(),
  set: vi.fn(),
};

function jwt(payload: Record<string, unknown>) {
  const encoded = Buffer.from(JSON.stringify(payload)).toString("base64url");
  return `header.${encoded}.signature`;
}

beforeEach(() => {
  process.env.NEXTAUTH_SECRET = "test-secret";
  process.env.NEXTAUTH_URL = "http://localhost:3000";
  cookieStore.getAll.mockReset();
  cookieStore.delete.mockReset();
  cookieStore.set.mockReset();
  cookieStore.getAll.mockReturnValue([
    { name: "next-auth.session-token.0", value: "old-cookie" },
    { name: "next-auth.csrf-token", value: "csrf" },
    { name: "theme", value: "dark" },
  ]);
  mocks.cookies.mockReset();
  mocks.cookies.mockResolvedValue(cookieStore);
  mocks.headers.mockReset();
  mocks.headers.mockResolvedValue(new Headers());
  mocks.getToken.mockReset();
  mocks.encode.mockReset();
  vi.unstubAllGlobals();
});

describe("session cookie management", () => {
  it("deletes only NextAuth cookies", async () => {
    await clearAuthCookies();

    expect(cookieStore.delete.mock.calls.map(([name]) => name)).toEqual([
      "next-auth.session-token.0",
      "next-auth.csrf-token",
    ]);
  });

  it("stores the refreshed JWT in the NextAuth cookie", async () => {
    const staleTokens = {
      access_token: "stale-access",
      refresh_token: "stale-refresh",
    };
    mocks.getToken.mockResolvedValue({
      data: {
        user: { id: 7, name: "old-name", email: "old@example.com", role: "User" },
        tokens: staleTokens,
        validity: { valid_until: 1, refresh_until: 2 },
      },
    });
    mocks.encode.mockResolvedValue("encoded-refreshed-session");
    const refreshedTokens = {
      access_token: jwt({
        nameid: "7",
        name: "user",
        email: "user@example.com",
        role: "Admin",
        exp: 500,
      }),
      refresh_token: jwt({
        nameid: "7",
        name: "user",
        email: "user@example.com",
        role: "Admin",
        exp: 900,
      }),
    };
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(JSON.stringify(refreshedTokens), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        })
      )
    );

    const accessToken = await refreshSessionCookie("http://api");

    expect(accessToken).toBe(refreshedTokens.access_token);
    expect(cookieStore.delete).toHaveBeenCalledWith(
      "next-auth.session-token.0"
    );
    expect(cookieStore.set).toHaveBeenCalledWith(
      "next-auth.session-token",
      "encoded-refreshed-session",
      expect.objectContaining({ httpOnly: true, path: "/", secure: false })
    );
  });
});
