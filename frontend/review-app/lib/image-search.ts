export const MIN_IMAGE_SEARCH_LENGTH = 2;

export const MAX_IMAGE_SEARCH_LENGTH = 100;

/**
 * A category supports an automatic poster search when the API's provider
 * resolver claims it. The list arrives from `GET /admin/image-search/categories`
 * so this file never holds a second copy of the provider setup that could drift
 * from the backend.
 */
export function supportsImageSearch(
  categoryName: string | null | undefined,
  supportedCategories: readonly string[]
): boolean {
  if (!categoryName) {
    return false;
  }

  const normalized = categoryName.trim().toLowerCase();
  return supportedCategories.some(
    (name) => name.trim().toLowerCase() === normalized
  );
}

/**
 * The button needs a supported category and a term the API will accept; the
 * title is what the provider searches for, so an empty box is not a search.
 */
export function canSearchImages(
  categoryName: string | null | undefined,
  title: string,
  supportedCategories: readonly string[]
): boolean {
  return (
    supportsImageSearch(categoryName, supportedCategories) &&
    title.trim().length >= MIN_IMAGE_SEARCH_LENGTH
  );
}
