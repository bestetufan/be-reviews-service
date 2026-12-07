"use client";

import useImageLoadError from "@/lib/use-image-load-error";
import type { ItemModel } from "@/types/models";

const TINTS = ["poster-0", "poster-1", "poster-2", "poster-3"] as const;

/**
 * Cover art for an item. A working `imageUrl` shows that image; a missing or
 * failed URL falls back to art drawn from the item itself, so the API can store
 * a URL without the catalogue ever holding a binary.
 *
 * The stored URL can point at any host the administrator pasted, so this is a
 * plain `<img>`: the Next.js image optimizer would need a remote-pattern
 * allow-list for every provider and would proxy their traffic. `no-referrer`
 * keeps the hosting site from learning where the visitor came from.
 *
 * The tint of the fallback follows the id rather than the category: neighbouring
 * cards then never share a colour, and a new category needs no palette of its
 * own. `size` only changes proportions, so the home grid and the item header use
 * a full-bleed card surface or a narrower hero panel.
 */
export default function ItemPoster({
  item,
  size = "card",
}: {
  item: Pick<ItemModel, "id" | "name" | "imageUrl">;
  size?: "card" | "hero" | "poster";
}) {
  const posterClass =
    size === "hero"
      ? "poster w-[38%]"
      : size === "poster"
        ? "pointer-events-none absolute inset-0 overflow-hidden"
        : "poster poster-card";
  const imageUrl = item.imageUrl?.trim();
  const { imageRef, hasError, onError } = useImageLoadError(imageUrl);

  if (imageUrl && !hasError) {
    return (
      <div
        aria-hidden="true"
        className={`${posterClass} opacity-100 dark:opacity-100`}
      >
        {/* eslint-disable-next-line @next/next/no-img-element -- see the component comment */}
        <img
          ref={imageRef}
          src={imageUrl}
          alt=""
          loading="lazy"
          referrerPolicy="no-referrer"
          onError={onError}
          className="size-full object-cover"
        />
      </div>
    );
  }

  const initial = item.name.trim().charAt(0).toUpperCase();
  const tint = TINTS[item.id % TINTS.length];
  const glyph =
    size === "hero"
      ? "text-[11rem]"
      : size === "poster"
        ? "text-[5rem]"
        : "text-[7.5rem]";

  return (
    <div aria-hidden="true" className={`${posterClass} ${tint}`}>
      <span
        className={`absolute top-1/2 -right-3 -translate-y-1/2 -rotate-6 ${glyph} leading-none font-black tracking-tighter text-ink/10 select-none dark:text-night/50`}
      >
        {initial}
      </span>
    </div>
  );
}
