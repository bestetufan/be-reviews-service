import { describe, expect, it } from "vitest";

import { canSearchImages, supportsImageSearch } from "./image-search";

const SUPPORTED = ["Movies", "Series", "Anime", "Books", "Games"];

describe("supportsImageSearch", () => {
  it("matches a supported category ignoring case and surrounding space", () => {
    expect(supportsImageSearch("anime", SUPPORTED)).toBe(true);
    expect(supportsImageSearch("  Movies ", SUPPORTED)).toBe(true);
    expect(supportsImageSearch("books", SUPPORTED)).toBe(true);
    expect(supportsImageSearch("games", SUPPORTED)).toBe(true);
  });

  it("keeps a category the API does not report disabled", () => {
    expect(supportsImageSearch("POIs", SUPPORTED)).toBe(false);
    expect(supportsImageSearch("Podcasts", SUPPORTED)).toBe(false);
    expect(supportsImageSearch(undefined, SUPPORTED)).toBe(false);
  });

  it("has no built-in list once the API reports none", () => {
    expect(supportsImageSearch("Anime", [])).toBe(false);
  });
});

describe("canSearchImages", () => {
  it("needs both a supported category and a two-character term", () => {
    expect(canSearchImages("Anime", "cowboy bebop", SUPPORTED)).toBe(true);
    expect(canSearchImages("Books", "Animal Farm", SUPPORTED)).toBe(true);
    expect(canSearchImages("Games", "Hades", SUPPORTED)).toBe(true);
    expect(canSearchImages("Anime", "a", SUPPORTED)).toBe(false);
    expect(canSearchImages("POIs", "cowboy bebop", SUPPORTED)).toBe(false);
  });
});
