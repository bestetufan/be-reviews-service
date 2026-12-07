import { describe, expect, it } from "vitest";

import {
  hasSameGenreSelection,
  parseGenreSelection,
  resolveGenreSelection,
} from "./genre-filters";

describe("genre filter selection", () => {
  it("parses repeated URL values, trims them, and removes duplicates", () => {
    expect(parseGenreSelection([" Sci-Fi ", "Drama", "sci-fi", ""])).toEqual([
      "Sci-Fi",
      "Drama",
    ]);
    expect(parseGenreSelection("Drama")).toEqual(["Drama"]);
  });

  it("keeps only genres offered by the new category", () => {
    expect(
      resolveGenreSelection(
        ["Drama", "Western", "cizgi roman"],
        ["Çizgi Roman", "Comedy", "Drama"]
      )
    ).toEqual(["Drama", "Çizgi Roman"]);
    expect(resolveGenreSelection(["Western"], ["Drama"])).toEqual([]);
  });

  it("detects when a URL selection needs canonicalizing", () => {
    expect(hasSameGenreSelection(["Drama"], ["Drama"])).toBe(true);
    expect(hasSameGenreSelection(["Drama", "Western"], ["Drama"])).toBe(false);
  });
});
