import { beforeEach, describe, expect, it, vi } from "vitest";
import { NextRequest } from "next/server";

const mocks = vi.hoisted(() => ({
  apiBase: vi.fn(),
  clearAuthCookies: vi.fn(),
  refreshSessionCookie: vi.fn(),
}));

vi.mock("@/lib/backend", () => ({ apiBase: mocks.apiBase }));
vi.mock("@/lib/session-cookie", () => ({
  clearAuthCookies: mocks.clearAuthCookies,
  refreshSessionCookie: mocks.refreshSessionCookie,
}));

import { GET } from "@/app/session-expired/route";

beforeEach(() => {
  mocks.apiBase.mockReset();
  mocks.apiBase.mockReturnValue("http://api");
  mocks.clearAuthCookies.mockReset();
  mocks.refreshSessionCookie.mockReset();
});

describe("GET /session-expired", () => {
  it("expires auth cookies and redirects once to login after refresh fails", async () => {
    mocks.refreshSessionCookie.mockResolvedValue(null);
    const request = new NextRequest("http://localhost/session-expired");
    request.cookies.set("__Secure-next-auth.session-token.0", "stale-session");
    request.cookies.set("__Secure-next-auth.session-token.1", "stale-session");
    request.cookies.set("theme", "dark");
    mocks.clearAuthCookies.mockImplementation(async () => {
      const authCookieNames = request.cookies
        .getAll()
        .filter((cookie) => cookie.name.includes("next-auth."))
        .map((cookie) => cookie.name);
      request.cookies.delete(authCookieNames);
    });

    const response = await GET(request);

    expect(mocks.refreshSessionCookie).toHaveBeenCalledOnce();
    expect(mocks.clearAuthCookies).toHaveBeenCalledOnce();
    expect(response.status).toBe(307);
    expect(response.headers.get("location")).toBe(
      "http://localhost/login?reason=expired"
    );
    expect(response.cookies.getAll().map(({ name }) => name)).toEqual([
      "__Secure-next-auth.session-token.0",
      "__Secure-next-auth.session-token.1",
    ]);
    expect(
      response.cookies
        .getAll()
        .every((cookie) => {
          const expires =
            cookie.expires instanceof Date
              ? cookie.expires.getTime()
              : cookie.expires;
          return (
            expires === 0 &&
            cookie.path === "/" &&
            cookie.maxAge === 0 &&
            cookie.secure === true
          );
        })
    ).toBe(true);
  });

  it("does not retry a refresh already known to have failed", async () => {
    const request = new NextRequest(
      "http://localhost/session-expired?refresh=failed"
    );

    const response = await GET(request);

    expect(mocks.refreshSessionCookie).not.toHaveBeenCalled();
    expect(mocks.clearAuthCookies).toHaveBeenCalledOnce();
    expect(response.headers.get("location")).toBe(
      "http://localhost/login?reason=expired"
    );
  });

  it("keeps a refreshed session and returns to the requested app entry", async () => {
    mocks.refreshSessionCookie.mockResolvedValue("fresh-access");
    const request = new NextRequest("http://localhost/session-expired");

    const response = await GET(request);

    expect(mocks.clearAuthCookies).not.toHaveBeenCalled();
    expect(response.headers.get("location")).toBe("http://localhost/");
  });
});
