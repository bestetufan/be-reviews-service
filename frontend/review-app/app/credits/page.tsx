import Link from "next/link";

export const metadata = { title: "Credits" };

/**
 * The poster search reaches third-party catalogues, and their terms ask for
 * attribution. The page is a server component with no data: every provider added
 * later gets its own section with a logo and the sentence that provider requires,
 * so this file grows by one block instead of by a new page.
 */
export default function CreditsPage() {
  return (
    <div className="mx-auto max-w-2xl space-y-6">
      <Link href="/" className="btn btn-ghost">
        ← Discover
      </Link>

      <div className="card space-y-6 p-6">
        <div className="space-y-2">
          <h1 className="text-2xl font-black">Credits</h1>
          <p className="text-sm text-ink-2 dark:text-paper/70">
            Posters can be found through third-party catalogues. Picking one only
            saves its public address with the item; no image is copied or stored
            here.
          </p>
        </div>

        <section className="space-y-3 border-t border-edge pt-4 dark:border-edge-dark">
          <a
            href="https://www.themoviedb.org/"
            target="_blank"
            rel="noreferrer"
            className="inline-flex items-center gap-2"
          >
            {/* eslint-disable-next-line @next/next/no-img-element -- the supplied brand asset is a local file */}
            <img
              src="/tmdb-logo.svg"
              alt="TMDB"
              className="h-4 w-auto"
              loading="lazy"
            />
          </a>
          <p className="text-sm text-ink-2 dark:text-paper/70">
            This product uses the TMDB API but is not endorsed or certified by TMDB.
          </p>
        </section>

        <section className="space-y-3 border-t border-edge pt-4 dark:border-edge-dark">
          <a
            href="https://anilist.co/"
            target="_blank"
            rel="noreferrer"
            className="text-sm font-bold text-tomato hover:underline"
          >
            AniList
          </a>
          <p className="text-sm text-ink-2 dark:text-paper/70">
            Anime cover art comes from the AniList API. This application is an
            unofficial client and is not endorsed by or affiliated with AniList.
          </p>
        </section>

        <section className="space-y-3 border-t border-edge pt-4 dark:border-edge-dark">
          <a
            href="https://hardcover.app/"
            target="_blank"
            rel="noreferrer"
            className="text-sm font-bold text-tomato hover:underline"
          >
            Hardcover
          </a>
          <p className="text-sm text-ink-2 dark:text-paper/70">
            Book cover art comes from the Hardcover API. Covers are linked from
            Hardcover&apos;s public image addresses; this application is not
            affiliated with or endorsed by Hardcover.
          </p>
        </section>

        <section className="space-y-3 border-t border-edge pt-4 dark:border-edge-dark">
          <a
            href="https://www.igdb.com/"
            target="_blank"
            rel="noreferrer"
            className="text-sm font-bold text-tomato hover:underline"
          >
            IGDB.com
          </a>
          <p className="text-sm text-ink-2 dark:text-paper/70">
            Game cover art comes from the IGDB API, a Twitch service. Data is
            provided by IGDB.com; this application is not affiliated with or
            endorsed by IGDB or Twitch.
          </p>
        </section>
      </div>
    </div>
  );
}
