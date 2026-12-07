export const MAX_PROFILE_IMAGE_BYTES = 2 * 1024 * 1024;

export const PROFILE_IMAGE_TYPES = [
  "image/jpeg",
  "image/png",
  "image/webp",
] as const;

/**
 * The same rules the API enforces, applied in the browser so the user gets the
 * message next to the input instead of after a failed round trip.
 */
export function profileImageError(file: { size: number; type: string }): string | null {
  if (!PROFILE_IMAGE_TYPES.includes(file.type as (typeof PROFILE_IMAGE_TYPES)[number])) {
    return "Choose a JPEG, PNG or WebP image.";
  }
  if (file.size > MAX_PROFILE_IMAGE_BYTES) {
    return "Profile photos must be 2 MB or smaller.";
  }

  return null;
}
