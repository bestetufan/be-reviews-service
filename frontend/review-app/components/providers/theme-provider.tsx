"use client";
import { ThemeProvider as NextThemesProvider } from "next-themes";
import type { ThemeProviderProps } from "next-themes";

// next-themes writes a tiny inline script that applies the saved theme before
// paint. React 19 warns when that script is created during a client render
// (next-themes issue #387). Marking only the client copy as a data block keeps
// React quiet; the server copy still has no `type`, so it runs as script.
const scriptProps =
  typeof window === "undefined" ? undefined : { type: "application/json" };

export function ThemeProvider({ children, ...props }: ThemeProviderProps) {
  return (
    <NextThemesProvider
      attribute="class"
      // `class` puts `dark` on <html>, which is what the `dark:` variant reads.
      defaultTheme="system"
      enableSystem
      disableTransitionOnChange
      scriptProps={scriptProps}
      {...props}
    >
      {children}
    </NextThemesProvider>
  );
}
