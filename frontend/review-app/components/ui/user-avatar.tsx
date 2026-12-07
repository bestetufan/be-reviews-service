"use client";

import useImageLoadError from "@/lib/use-image-load-error";

const SIZES = {
  profile: "size-20 text-3xl",
  hero: "size-64 text-8xl",
  card: "size-9 text-sm",
  menu: "size-6 text-[0.7rem]",
} as const;

/**
 * A user's profile photo. The stored URL can point at any host, so this is a
 * plain `<img>` rather than the Next.js optimizer, which would need a
 * remote-pattern allow-list per provider. A URL that fails to load degrades to
 * the username initial instead of a broken image.
 */
export default function UserAvatar({
  imageUrl,
  username,
  size = "card",
  alt = "",
}: {
  imageUrl?: string | null;
  username?: string | null;
  size?: keyof typeof SIZES;
  alt?: string;
}) {
  const src = imageUrl?.trim();
  const { imageRef, hasError, onError } = useImageLoadError(src);
  const initial = (username ?? "?").trim().charAt(0).toUpperCase() || "?";

  if (src && !hasError) {
    return (
      // eslint-disable-next-line @next/next/no-img-element -- profile URLs may come from any host
      <img
        ref={imageRef}
        src={src}
        alt={alt}
        loading="lazy"
        referrerPolicy="no-referrer"
        onError={onError}
        className={`${SIZES[size]} shrink-0 rounded-full object-cover`}
      />
    );
  }

  return (
    <span
      aria-hidden="true"
      className={`grid ${SIZES[size]} shrink-0 place-items-center rounded-full bg-teal-2 font-black text-teal dark:bg-teal-lite/15 dark:text-teal-lite`}
    >
      {initial}
    </span>
  );
}
