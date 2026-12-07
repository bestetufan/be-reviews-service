import { NextResponse, type NextRequest } from "next/server";

import { apiBase } from "@/lib/backend";
import { clearAuthCookies, refreshSessionCookie } from "@/lib/session-cookie";

export async function GET(request: NextRequest) {
  const refreshFailed =
    request.nextUrl.searchParams.get("refresh") === "failed";

  if (!refreshFailed) {
    try {
      const accessToken = await refreshSessionCookie(
        apiBase(),
        request.headers
      );
      if (accessToken) {
        return NextResponse.redirect(new URL("/", request.url));
      }
    } catch {
      // A failed refresh is handled like a rejected refresh token below.
    }
  }

  const authCookieNames = request.cookies
    .getAll()
    .filter((cookie) => cookie.name.includes("next-auth."))
    .map((cookie) => cookie.name);

  await clearAuthCookies();
  const response = NextResponse.redirect(
    new URL("/login?reason=expired", request.url)
  );

  for (const name of authCookieNames) {
    response.cookies.set(name, "", {
      expires: new Date(0),
      httpOnly: true,
      maxAge: 0,
      path: "/",
      sameSite: "lax",
      secure: name.startsWith("__Secure-") || name.startsWith("__Host-"),
    });
  }

  return response;
}
