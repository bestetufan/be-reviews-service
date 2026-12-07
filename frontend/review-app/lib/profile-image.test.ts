import { describe, expect, it } from "vitest";

import { MAX_PROFILE_IMAGE_BYTES, profileImageError } from "@/lib/profile-image";

describe("profileImageError", () => {
  it("accepts a JPEG, PNG or WebP under the size limit", () => {
    for (const type of ["image/jpeg", "image/png", "image/webp"]) {
      expect(
        profileImageError({ size: MAX_PROFILE_IMAGE_BYTES, type })
      ).toBeNull();
    }
  });

  it("rejects any other content type", () => {
    expect(profileImageError({ size: 1024, type: "image/gif" })).toBe(
      "Choose a JPEG, PNG or WebP image."
    );
  });

  it("rejects a file over two megabytes", () => {
    expect(
      profileImageError({
        size: MAX_PROFILE_IMAGE_BYTES + 1,
        type: "image/png",
      })
    ).toBe("Profile photos must be 2 MB or smaller.");
  });
});
