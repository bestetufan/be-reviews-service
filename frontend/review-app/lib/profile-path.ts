/**
 * Public profile URLs are rooted at the username. Usernames are user input, so
 * every path segment is encoded rather than pasted into a URL as-is.
 */
export function profilePath(username: string): string {
  return `/${encodeURIComponent(username)}`;
}

export function profileListsPath(username: string): string {
  return `${profilePath(username)}/lists`;
}

export function profileListPath(username: string, listId: number): string {
  return `${profileListsPath(username)}/${listId}`;
}

export function profileReviewsPath(username: string): string {
  return `${profilePath(username)}/reviews`;
}

export function profileWatchlistPath(username: string): string {
  return `${profilePath(username)}/watchlist`;
}
