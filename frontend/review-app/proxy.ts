import { getToken } from "next-auth/jwt";
import { NextResponse, type NextRequest } from "next/server";

/**
 * Browsing is public: anyone can read items and their reviews. Only the pages
 * that act on behalf of a user require a session, and a signed-out visitor who
 * follows an old link lands on the home page instead of the sign-in form.
 */
export default async function proxy(request: NextRequest) {
  const token = await getToken({
    req: request,
    secret: process.env.NEXTAUTH_SECRET,
  });

  if (token) {
    return NextResponse.next();
  }

  return NextResponse.redirect(new URL("/", request.url));
}

export const config = {
  matcher: [
    "/lists/:path*",
    "/reviews/:path*",
    "/watchlist/:path*",
    "/profile/:path*",
    "/preferences/:path*",
    "/admin/:path*",
  ],
};
