export type GenreQueryValue = string | string[] | undefined;

function foldGenre(value: string): string {
  return value
    .normalize("NFD")
    .replace(/[\u0300-\u036f]/g, "")
    .toLowerCase();
}

export function parseGenreSelection(value: GenreQueryValue): string[] {
  const values = value === undefined ? [] : Array.isArray(value) ? value : [value];
  const seen = new Set<string>();

  return values.reduce<string[]>((selected, value) => {
    const genre = value.trim();
    const key = foldGenre(genre);

    if (genre && !seen.has(key)) {
      seen.add(key);
      selected.push(genre);
    }

    return selected;
  }, []);
}

export function resolveGenreSelection(
  requested: readonly string[],
  available: readonly string[]
): string[] {
  const availableByKey = new Map(
    available.map((genre) => [foldGenre(genre), genre])
  );
  const seen = new Set<string>();

  return requested.reduce<string[]>((selected, genre) => {
    const key = foldGenre(genre);
    const resolved = availableByKey.get(key);

    if (resolved && !seen.has(key)) {
      seen.add(key);
      selected.push(resolved);
    }

    return selected;
  }, []);
}

export function hasSameGenreSelection(
  requested: readonly string[],
  resolved: readonly string[]
): boolean {
  return (
    requested.length === resolved.length &&
    requested.every((genre, index) => genre === resolved[index])
  );
}
