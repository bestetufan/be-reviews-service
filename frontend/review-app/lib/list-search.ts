export const LIST_SEARCH_MAX_LENGTH = 100;

/**
 * Reads the `q` query value. Blank input means "no search", and an overly long
 * value is trimmed to the same limit the search boxes enforce, so a
 * hand-edited URL cannot produce an unusably long filter.
 */
export function parseListSearch(value?: string): string | undefined {
  const search = value?.trim();
  if (!search) {
    return undefined;
  }

  return search.slice(0, LIST_SEARCH_MAX_LENGTH);
}

/**
 * Case-insensitive substring match over every field that identifies an entry.
 * An empty search matches everything, which keeps the unfiltered list untouched.
 */
export function matchesListSearch(
  values: (string | null | undefined)[],
  search?: string
): boolean {
  if (!search) {
    return true;
  }

  const needle = search.toLowerCase();
  return values.some((value) => value?.toLowerCase().includes(needle));
}
