import { cookies, headers } from "next/headers";
import { encode, getToken } from "next-auth/jwt";
import type { BackendJWT, DecodedJWT } from "next-auth";
import type { JWT } from "next-auth/jwt";
import { jwtDecode } from "jwt-decode";
import { NextRequest } from "next/server";

const SESSION_MAX_AGE_SECONDS = 30 * 24 * 60 * 60;
const COOKIE_CHUNK_SIZE = 3900;

function sessionCookieSettings() {
  const secure =
    process.env.NEXTAUTH_URL?.startsWith("https://") ?? Boolean(process.env.VERCEL);

  return {
    name: `${secure ? "__Secure-" : ""}next-auth.session-token`,
    secure,
  };
}

export async function clearAuthCookies(): Promise<void> {
  const store = await cookies();

  for (const cookie of store.getAll()) {
    if (cookie.name.includes("next-auth.")) {
      store.delete(cookie.name);
    }
  }
}

export async function refreshSessionCookie(
  apiBaseUrl: string,
  requestHeaders?: Headers
): Promise<string | null> {
  const secret = process.env.NEXTAUTH_SECRET;
  if (!secret) {
    throw new Error("NEXTAUTH_SECRET is not configured.");
  }

  const cookie = sessionCookieSettings();
  const req = new NextRequest("http://localhost", {
    headers: requestHeaders ?? new Headers(await headers()),
  });
  const token = await getToken({
    req,
    secret,
    cookieName: cookie.name,
    secureCookie: cookie.secure,
  });
  const refreshToken = token?.data?.tokens.refresh_token;

  if (!token || !refreshToken) {
    return null;
  }

  const response = await fetch(`${apiBaseUrl}/users/refresh`, {
    method: "POST",
    body: JSON.stringify({ refresh_token: refreshToken }),
    headers: { "Content-Type": "application/json" },
    cache: "no-store",
  });

  if (!response.ok) {
    return null;
  }

  const tokens: BackendJWT = await response.json();
  const access = jwtDecode<DecodedJWT>(tokens.access_token);
  const refresh = jwtDecode<DecodedJWT>(tokens.refresh_token);
  const updatedToken: JWT = {
    ...token,
    data: {
      ...token.data,
      user: {
        ...token.data.user,
        // The token no longer carries the handle; keep the one the session
        // captured at sign-in (or after a rename).
        email: access.email,
        id: Number(access.nameid),
        role: access.role,
      },
      tokens,
      validity: {
        valid_until: access.exp,
        refresh_until: refresh.exp,
      },
    },
    error: undefined,
  };
  const encoded = await encode({
    token: updatedToken,
    secret,
    maxAge: SESSION_MAX_AGE_SECONDS,
  });
  const store = await cookies();

  for (const existing of store.getAll()) {
    if (
      existing.name === cookie.name ||
      existing.name.startsWith(`${cookie.name}.`)
    ) {
      store.delete(existing.name);
    }
  }

  const options = {
    httpOnly: true,
    sameSite: "lax" as const,
    path: "/",
    secure: cookie.secure,
    maxAge: SESSION_MAX_AGE_SECONDS,
  };
  const chunks = encoded.match(new RegExp(`.{1,${COOKIE_CHUNK_SIZE}}`, "g")) ?? [];

  if (chunks.length === 1) {
    store.set(cookie.name, chunks[0], options);
  } else {
    chunks.forEach((value, index) => {
      store.set(`${cookie.name}.${index}`, value, options);
    });
  }

  return tokens.access_token;
}
