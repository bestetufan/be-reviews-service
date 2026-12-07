import { beforeEach, describe, expect, it, vi } from "vitest";

const mocks = vi.hoisted(() => ({
  getServerSession: vi.fn(),
  redirect: vi.fn(),
  clearAuthCookies: vi.fn(),
  refreshSessionCookie: vi.fn(),
  headers: vi.fn(),
}));

vi.mock("next-auth", () => ({
  getServerSession: mocks.getServerSession,
}));
vi.mock("@/lib/auth", () => ({ authOptions: {} }));
vi.mock("@/lib/session-cookie", () => ({
  clearAuthCookies: mocks.clearAuthCookies,
  refreshSessionCookie: mocks.refreshSessionCookie,
}));
vi.mock("next/headers", () => ({ headers: mocks.headers }));
vi.mock("next/navigation", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("next/navigation")>();
  return { ...actual, redirect: mocks.redirect };
});

import {
  backend,
  countItems,
  getPublicProfile,
  getPublicProfileByUsername,
  listMyWatchlist,
  listUserLists,
} from "@/lib/backend";

const signedInSession = {
  user: { id: 1, name: "user", email: "user@example.com", role: "User" },
  tokens: { access_token: "stale-access", refresh_token: "refresh" },
  validity: { valid_until: 1, refresh_until: 2 },
};

function redirectError(destination: string) {
  return Object.assign(new Error("NEXT_REDIRECT"), {
    digest: `NEXT_REDIRECT;push;${destination};307;`,
  });
}

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

describe("backend availability", () => {
  it("returns a zero count instead of a runtime error while the API is restarting", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockRejectedValue(new Error("ECONNREFUSED"))
    );

    await expect(countItems()).resolves.toBe(0);
  });

  it("sends multiple selected genres as repeated query parameters", async () => {
    const fetch = vi.fn().mockResolvedValue(jsonResponse(3));
    vi.stubGlobal("fetch", fetch);

    await expect(countItems("Dune", 2, ["Sci-Fi", "Drama"])).resolves.toBe(3);

    const url = new URL(fetch.mock.calls[0][0] as string);
    expect(url.searchParams.getAll("genre")).toEqual(["Sci-Fi", "Drama"]);
    expect(url.searchParams.get("categoryId")).toBe("2");
    expect(url.searchParams.get("search")).toBe("Dune");
  });
});

describe("public profile reads", () => {
  it("reads a profile without attaching the session token", async () => {
    const fetch = vi.fn().mockResolvedValue(
      jsonResponse({ id: 2, username: "demo", createdAt: "2026-01-01T00:00:00Z" })
    );
    vi.stubGlobal("fetch", fetch);

    await expect(getPublicProfile(2)).resolves.toMatchObject({
      username: "demo",
    });
    expect(fetch.mock.calls[0][1].headers.get("Authorization")).toBeNull();
  });

  it("degrades a failed list read to an empty list", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockRejectedValue(new Error("ECONNREFUSED"))
    );

    await expect(listUserLists(2)).resolves.toEqual([]);
  });

  it("addresses the profile lookup by username and encodes it", async () => {
    const fetch = vi.fn().mockResolvedValue(
      jsonResponse({
        id: 2,
        username: "demo user",
        createdAt: "2026-01-01T00:00:00Z",
      })
    );
    vi.stubGlobal("fetch", fetch);

    await expect(getPublicProfileByUsername("demo user")).resolves.toMatchObject({
      username: "demo user",
    });

    expect(fetch.mock.calls[0][0]).toBe(
      "http://api/users/by-username/demo%20user"
    );
    expect(fetch.mock.calls[0][1].headers.get("Authorization")).toBeNull();
  });
});

beforeEach(() => {
  process.env.API_BASEURI = "http://api";
  mocks.getServerSession.mockReset();
  mocks.getServerSession.mockResolvedValue(signedInSession);
  mocks.redirect.mockReset();
  mocks.redirect.mockImplementation((destination: string) => {
    throw redirectError(destination);
  });
  mocks.clearAuthCookies.mockReset();
  mocks.refreshSessionCookie.mockReset();
  mocks.headers.mockReset();
  mocks.headers.mockResolvedValue(new Headers());
  delete process.env.TRUSTED_CLIENT_IP_HEADER;
  vi.unstubAllGlobals();
});

describe("backend authentication failures", () => {
  it("sends a render-time 401 through the session cleanup route", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(null, { status: 401 })));

    await expect(
      backend("/admin/categories", {}, { auth: true })
    ).rejects.toMatchObject({
      digest: "NEXT_REDIRECT;push;/session-expired;307;",
    });

    expect(mocks.redirect).toHaveBeenCalledWith("/session-expired");
    expect(mocks.refreshSessionCookie).not.toHaveBeenCalled();
    expect(mocks.clearAuthCookies).not.toHaveBeenCalled();
  });

  it("clears the session and redirects after a server-action refresh fails", async () => {
    mocks.refreshSessionCookie.mockResolvedValue(null);
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(null, { status: 401 })));

    await expect(
      backend("/categories/1", {}, { auth: true, context: "action" })
    ).rejects.toMatchObject({
      digest: "NEXT_REDIRECT;push;/login?reason=expired;307;",
    });

    expect(mocks.clearAuthCookies).toHaveBeenCalledOnce();
    expect(mocks.redirect).toHaveBeenCalledWith("/login?reason=expired");
  });

  it("refreshes and retries a server-action request only once", async () => {
    const fetch = vi
      .fn()
      .mockResolvedValueOnce(new Response(null, { status: 401 }))
      .mockResolvedValueOnce(jsonResponse({ updated: true }));
    mocks.refreshSessionCookie.mockResolvedValue("fresh-access");
    vi.stubGlobal("fetch", fetch);

    await expect(
      backend<{ updated: boolean }>(
        "/categories/1",
        {},
        { auth: true, context: "action" }
      )
    ).resolves.toEqual({ updated: true });

    expect(fetch).toHaveBeenCalledTimes(2);
    expect(fetch.mock.calls[1][1].headers.get("Authorization")).toBe(
      "Bearer fresh-access"
    );
    expect(mocks.clearAuthCookies).not.toHaveBeenCalled();
  });

  it("does not turn a retry 401 into a successful result", async () => {
    mocks.refreshSessionCookie.mockResolvedValue("fresh-access");
    vi.stubGlobal(
      "fetch",
      vi
        .fn()
        .mockResolvedValueOnce(new Response(null, { status: 401 }))
        .mockResolvedValueOnce(new Response(null, { status: 401 }))
    );

    await expect(
      backend("/categories/1", {}, { auth: true, context: "action" })
    ).rejects.toMatchObject({
      digest: "NEXT_REDIRECT;push;/login?reason=expired;307;",
    });
    expect(mocks.clearAuthCookies).toHaveBeenCalledOnce();
  });

  it("does not redirect for an explicitly anonymous 401", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        jsonResponse({ detail: "Invalid request." }, 401)
      )
    );

    await expect(
      backend("/auth/reset-password", {}, { auth: false })
    ).rejects.toMatchObject({ name: "ApiError", status: 401 });
    expect(mocks.redirect).not.toHaveBeenCalled();
    expect(mocks.clearAuthCookies).not.toHaveBeenCalled();
  });

  it("lets a credential-check 401 reach the caller without refreshing", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        jsonResponse({ detail: "Invalid username or password." }, 401)
      )
    );

    await expect(
      backend(
        "/users/me",
        { method: "DELETE" },
        { auth: true, context: "action", allowUnauthorized: true }
      )
    ).rejects.toMatchObject({
      name: "ApiError",
      status: 401,
      message: "Invalid username or password.",
    });
    expect(mocks.refreshSessionCookie).not.toHaveBeenCalled();
    expect(mocks.redirect).not.toHaveBeenCalled();
  });

  it("does not let quietly swallow a 401 redirect", async () => {
    vi.stubGlobal("fetch", vi.fn().mockResolvedValue(new Response(null, { status: 401 })));

    await expect(listMyWatchlist()).rejects.toMatchObject({
      digest: "NEXT_REDIRECT;push;/session-expired;307;",
    });
  });
});

describe("forwarded client address", () => {
  it("forwards the trusted proxy header to the API", async () => {
    process.env.TRUSTED_CLIENT_IP_HEADER = "x-forwarded-for";
    mocks.headers.mockResolvedValue(
      new Headers({ "x-forwarded-for": "203.0.113.7, 10.0.0.2" })
    );
    const fetch = vi.fn().mockResolvedValue(jsonResponse([]));
    vi.stubGlobal("fetch", fetch);

    await backend("/items", {});

    expect(fetch.mock.calls[0][1].headers.get("X-Forwarded-For")).toBe(
      "203.0.113.7, 10.0.0.2"
    );
  });

  it("keeps the header off the wire unless a trusted header is configured", async () => {
    const fetch = vi.fn().mockResolvedValue(jsonResponse([]));
    vi.stubGlobal("fetch", fetch);

    await backend("/items", {});

    expect(fetch.mock.calls[0][1].headers.get("X-Forwarded-For")).toBeNull();
    expect(mocks.headers).not.toHaveBeenCalled();
  });

  it("does not fail when there is no incoming request to read", async () => {
    process.env.TRUSTED_CLIENT_IP_HEADER = "x-forwarded-for";
    mocks.headers.mockRejectedValue(new Error("outside a request"));
    const fetch = vi.fn().mockResolvedValue(jsonResponse([]));
    vi.stubGlobal("fetch", fetch);

    await backend("/items", {});

    expect(fetch.mock.calls[0][1].headers.get("X-Forwarded-For")).toBeNull();
  });
});

describe("rate-limit metadata", () => {
  it("reads the Retry-After seconds from a 429", async () => {
    vi.stubGlobal(
      "fetch",
      vi.fn().mockResolvedValue(
        new Response(null, {
          status: 429,
          headers: { "Retry-After": "120" },
        })
      )
    );

    await expect(
      backend("/auth/forgot-password", { method: "POST" }, { auth: false })
    ).rejects.toMatchObject({
      name: "ApiError",
      status: 429,
      retryAfterSeconds: 120,
    });
  });
});
