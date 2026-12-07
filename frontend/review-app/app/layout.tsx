import type { Metadata } from "next";
import { Inter } from "next/font/google";
import { unstable_rethrow } from "next/navigation";
import { getServerSession } from "next-auth";

import "./globals.css";
import { authOptions } from "@/lib/auth";
import { ApiError, getMyProfile } from "@/lib/backend";
import RefreshOnFocus from "@/components/providers/refresh-on-focus";
import { ThemeProvider } from "@/components/providers/theme-provider";
import SessionGuard from "@/components/providers/session-guard";
import SessionWrapperProvider from "@/components/providers/session-wrapper-provider";
import SiteFooter from "@/components/ui/site-footer";
import SiteHeader from "@/components/ui/site-header";

const inter = Inter({ subsets: ["latin"] });

export const metadata: Metadata = {
  title: {
    default: "BE Reviews",
    template: "%s · BE Reviews",
  },
  description:
    "Honest takes on films, games, books and more, written by people who actually finished them.",
};

export default async function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode;
}>) {
  // Read the session once on the server and hand it to the provider, so the
  // client does not start with an empty session and then fetch it again.
  const activeSession = await getServerSession(authOptions);
  let session = activeSession?.error ? null : activeSession;

  // The account menu shows the stored photo. The backend token carries only the
  // name, so the header reads the current profile once per render.
  let imageUrl: string | null = null;
  if (session) {
    try {
      imageUrl = (await getMyProfile({ allowUnauthorized: true })).imageUrl ?? null;
    } catch (error) {
      unstable_rethrow(error);
      if (error instanceof ApiError && error.status === 401) {
        session = null;
      }
    }
  }

  return (
    <html lang="en" suppressHydrationWarning>
      <body className={`${inter.className} min-h-dvh`} suppressHydrationWarning>
        <ThemeProvider>
          <SessionWrapperProvider session={session}>
            <SessionGuard />
            <RefreshOnFocus />
            <SiteHeader imageUrl={imageUrl} />
            <main className="mx-auto w-full max-w-6xl px-4 pt-8 pb-4 sm:px-6">
              {children}
            </main>
            <SiteFooter />
          </SessionWrapperProvider>
        </ThemeProvider>
      </body>
    </html>
  );
}
