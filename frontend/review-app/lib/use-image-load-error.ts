"use client";

import { useCallback, useState } from "react";

/**
 * Tracks whether the image at `src` loaded or failed. `hasLoaded` lets a caller
 * keep the frame hidden until there is something to show, so a slow or broken
 * address does not leave an empty box behind.
 */
export default function useImageLoadError(src: string | undefined) {
  const [failedSrc, setFailedSrc] = useState<string | null>(null);
  const [loadedSrc, setLoadedSrc] = useState<string | null>(null);

  // A callback ref instead of an object ref: React runs it once the element is
  // in the DOM and again when `src` changes, which covers the cached image that
  // is already complete before a load event can fire. Comparing the recorded
  // address with `src` makes a reset effect unnecessary.
  const imageRef = useCallback(
    (image: HTMLImageElement | null) => {
      if (!src || !image || !image.complete) {
        return;
      }

      if (image.naturalWidth === 0) {
        setFailedSrc(src);
      } else {
        setLoadedSrc(src);
      }
    },
    [src]
  );

  const onError = useCallback(() => setFailedSrc(src ?? null), [src]);
  const onLoad = useCallback(() => setLoadedSrc(src ?? null), [src]);

  return {
    imageRef,
    hasError: Boolean(src && failedSrc === src),
    hasLoaded: Boolean(src && loadedSrc === src),
    onError,
    onLoad,
  };
}
