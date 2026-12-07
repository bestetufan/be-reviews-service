import Link from "next/link";

import SiteNav from "./site-nav";
import ThemeSwitch from "./theme-switch";

export default function SiteHeader({ imageUrl }: { imageUrl?: string | null }) {
  return (
    <header className="sticky top-0 z-40 border-b border-edge/80 bg-paper/85 backdrop-blur dark:border-edge-dark/80 dark:bg-night/85">
      <div className="mx-auto flex w-full max-w-6xl items-center gap-3 px-4 py-3 sm:px-6">
        <Link href="/" className="group flex items-center gap-2.5">
          <span className="grid size-9 place-items-center rounded-2xl bg-tomato text-sm font-black text-white transition-transform duration-200 group-hover:-rotate-6">
            BE
          </span>
          <span className="hidden text-lg font-black tracking-tight sm:block">
            Reviews
          </span>
        </Link>
        <SiteNav imageUrl={imageUrl} />
        <ThemeSwitch />
      </div>
    </header>
  );
}
