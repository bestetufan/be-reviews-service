import type { NextConfig } from "next";

const nextConfig: NextConfig = {
  experimental: {
    serverActions: {
      // The profile form uploads through a server action. The default 1 MB
      // cap would reject images the API accepts up to 2 MB.
      bodySizeLimit: "3mb",
    },
  },
  async headers() {
    return [
      {
        // The reset link carries its token in the query string. Without this
        // header any outbound link or image on the page would leak it in the
        // Referer, even though the page clears the address bar on mount.
        source: "/reset-password",
        headers: [{ key: "Referrer-Policy", value: "no-referrer" }],
      },
    ];
  },
};

export default nextConfig;
