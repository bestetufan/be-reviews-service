import { getServerSession } from "next-auth";
import { redirect, unstable_rethrow } from "next/navigation";
import type { UserObject } from "next-auth";

import { authOptions } from "@/lib/auth";
import { forwardedClientHeaders } from "@/lib/client-ip";
import { ITEM_PICKER_LIMIT } from "@/lib/item-picker";
import { clearAuthCookies, refreshSessionCookie } from "@/lib/session-cookie";
import type {
  CategoryModel,
  GenreModel,
  ImageCandidateModel,
  ItemModel,
  ItemOptionModel,
  PublicUserProfileModel,
  ReviewModel,
  UserListModel,
  UserPageModel,
  UserProfileModel,
  WatchlistModel,
} from "@/types/models";

const PAGE_SIZE = 6;

export class ApiError extends Error {
  readonly status: number;
  /**
   * The API's Retry-After, in whole seconds, when it rate-limited the request.
   * Forms use it to keep submit disabled for the same window.
   */
  readonly retryAfterSeconds?: number;

  constructor(message: string, status: number, retryAfterSeconds?: number) {
    super(message);
    this.name = "ApiError";
    this.status = status;
    this.retryAfterSeconds = retryAfterSeconds;
  }
}

function retryAfterSeconds(value: string | null): number | undefined {
  if (!value) {
    return undefined;
  }

  // The API writes Retry-After as whole seconds, never as an HTTP-date.
  const seconds = Number(value);
  return Number.isFinite(seconds) && seconds >= 0
    ? Math.ceil(seconds)
    : undefined;
}

export function apiBase(): string {
  const base = process.env.API_BASEURI;
  if (!base) {
    throw new ApiError("API_BASEURI is not configured.", 500);
  }
  return base.replace(/\/+$/, "");
}

async function session() {
  return getServerSession(authOptions);
}

/**
 * The signed-in user, or null when the visitor is browsing anonymously.
 * Never expose the tokens here: callers only need the identity.
 */
export async function currentUser(): Promise<UserObject | null> {
  const active = await session();
  return active?.user ?? null;
}

async function errorMessage(response: Response): Promise<string> {
  try {
    const body = (await response.json()) as {
      detail?: string;
      title?: string;
      errors?: Record<string, string[]>;
    };
    if (body.detail) {
      return body.detail;
    }
    const firstValidation = body.errors
      ? Object.values(body.errors).flat()[0]
      : undefined;
    return firstValidation ?? body.title ?? `The server answered ${response.status}.`;
  } catch {
    return `The server answered ${response.status}.`;
  }
}

/**
 * Server-only call into the review API. The access token is attached here and
 * never leaves the server; client components reach this through server actions.
 */
export async function backend<T>(
  path: string,
  init: RequestInit = {},
  options: {
    auth?: boolean;
    context?: "action" | "render";
    /**
     * Some endpoints answer 401 for a rejected credential rather than an
     * expired session, such as the current password on account deletion. The
     * caller then wants the API message, not the refresh flow.
     */
    allowUnauthorized?: boolean;
  } = {}
): Promise<T> {
  const active = await session();
  const headers = new Headers(init.headers);
  const token = active?.tokens.access_token;
  const authenticated = options.auth ?? Boolean(token);
  const context = options.context ?? "render";

  if (authenticated && active?.error) {
    if (context === "action") {
      await clearAuthCookies();
      redirect("/login?reason=expired");
    }
    redirect("/session-expired?refresh=failed");
  }

  // A FormData body sets its own multipart boundary; forcing JSON here would
  // strip it and the API would receive an unparsable body.
  if (typeof init.body === "string") {
    headers.set("Content-Type", "application/json");
  }
  if (token && options.auth !== false) {
    headers.set("Authorization", `Bearer ${token}`);
  }

  // The browser address has to travel with the server-side call, or the API
  // rate limiter would put every visitor in the Next server's partition.
  for (const [name, value] of Object.entries(await forwardedClientHeaders())) {
    if (!headers.has(name)) {
      headers.set(name, value);
    }
  }

  let response = await fetchWithTransientRetry(`${apiBase()}${path}`, {
    ...init,
    headers,
    cache: "no-store",
  });

  if (
    response.status === 401 &&
    authenticated &&
    !options.allowUnauthorized
  ) {
    if (context === "render") {
      redirect("/session-expired");
    }

    let accessToken: string | null;
    try {
      accessToken = await refreshSessionCookie(apiBase());
    } catch {
      accessToken = null;
    }

    if (!accessToken) {
      await clearAuthCookies();
      redirect("/login?reason=expired");
    }

    headers.set("Authorization", `Bearer ${accessToken}`);
    response = await fetchWithTransientRetry(`${apiBase()}${path}`, {
      ...init,
      headers,
      cache: "no-store",
    });

    if (response.status === 401) {
      await clearAuthCookies();
      redirect("/login?reason=expired");
    }
  }

  if (!response.ok) {
    throw new ApiError(
      await errorMessage(response),
      response.status,
      retryAfterSeconds(response.headers.get("retry-after"))
    );
  }
  if (response.status === 204) {
    return undefined as unknown as T;
  }
  return (await response.json()) as T;
}

async function quietly<T>(work: () => Promise<T>, fallback: T): Promise<T> {
  try {
    return await work();
  } catch (error) {
    unstable_rethrow(error);
    console.error("Backend request failed:", error);
    return fallback;
  }
}

async function fetchWithTransientRetry(
  url: string,
  init: RequestInit
): Promise<Response> {
  const method = init.method?.toUpperCase() ?? "GET";
  const attempts = method === "GET" || method === "HEAD" ? 3 : 1;

  for (let attempt = 1; attempt <= attempts; attempt++) {
    try {
      return await fetch(url, init);
    } catch (error) {
      if (attempt === attempts) {
        throw error;
      }
      await new Promise((resolve) => setTimeout(resolve, attempt * 200));
    }
  }

  throw new Error("Backend request failed.");
}

export async function listItems(
  search?: string,
  categoryId?: number,
  pageIndex = 1,
  pageSize = PAGE_SIZE,
  genres?: string | readonly string[]
): Promise<ItemModel[]> {
  const params = new URLSearchParams({
    pageIndex: String(pageIndex),
    pageSize: String(pageSize),
  });

  if (search?.trim()) {
    params.set("search", search.trim());
  }
  if (categoryId) {
    params.set("categoryId", String(categoryId));
  }
  appendGenreFilters(params, genres);

  return quietly(() => backend<ItemModel[]>(`/items?${params}`), []);
}

export async function countItems(
  search?: string,
  categoryId?: number,
  genres?: string | readonly string[]
): Promise<number> {
  const params = new URLSearchParams();

  if (search?.trim()) {
    params.set("search", search.trim());
  }
  if (categoryId) {
    params.set("categoryId", String(categoryId));
  }
  appendGenreFilters(params, genres);

  return quietly(() => backend<number>(`/items/count?${params}`), 0);
}

function appendGenreFilters(
  params: URLSearchParams,
  genres?: string | readonly string[]
): void {
  const values = typeof genres === "string" ? [genres] : (genres ?? []);

  for (const genre of values) {
    if (genre.trim()) {
      params.append("genre", genre.trim());
    }
  }
}

/**
 * The genre names the filter offers, busiest first. Narrowing to a category
 * keeps the pills free of genres that only exist elsewhere; the order lets the
 * row keep the most useful chips when it collapses the rest behind More.
 */
export async function listItemGenres(
  categoryId?: number
): Promise<string[]> {
  const params = new URLSearchParams();

  if (categoryId) {
    params.set("categoryId", String(categoryId));
  }

  const genres = await quietly(
    () =>
      backend<{ name: string; itemCount: number }[]>(`/items/genres?${params}`),
    []
  );

  return genres.map((genre) => genre.name);
}

/**
 * Public profiles whose username matches the term. The browse page shows them
 * next to the item results; a failure leaves the section empty instead of
 * breaking the page.
 */
export async function searchUsers(term: string): Promise<PublicUserProfileModel[]> {
  const query = term.trim();

  if (!query) {
    return [];
  }

  const params = new URLSearchParams({ search: query });

  return quietly(
    () => backend<PublicUserProfileModel[]>(`/users/search?${params}`),
    []
  );
}

export async function listCategories(): Promise<CategoryModel[]> {
  return quietly(() => backend<CategoryModel[]>("/categories"), []);
}

/**
 * The shared genre catalogue. The admin item form searches it, so a genre
 * created for one item is offered for the next one as well.
 */
export async function listGenres(): Promise<GenreModel[]> {
  return quietly(() => backend<GenreModel[]>("/genres"), []);
}

export async function getItem(id: number): Promise<ItemModel> {
  return backend<ItemModel>(`/items/${id}`);
}

/**
 * The item labels the administrator's picker offers. Only the id, the name and
 * the category travel: the form never loads the catalogue, so the query stays
 * cheap however many items exist.
 */
export async function searchItemOptions(
  term: string,
  limit = ITEM_PICKER_LIMIT
): Promise<ItemOptionModel[]> {
  const params = new URLSearchParams({
    q: term.trim(),
    limit: String(limit),
  });

  return backend<ItemOptionModel[]>(`/items/search?${params}`);
}

export async function getItemReviews(id: number): Promise<ReviewModel[]> {
  return quietly(() => backend<ReviewModel[]>(`/items/${id}/reviews`), []);
}

export async function listMyReviews(): Promise<ReviewModel[]> {
  return quietly(() => backend<ReviewModel[]>("/reviews", {}, { auth: true }), []);
}

export async function listMyWatchlist(): Promise<WatchlistModel[]> {
  return quietly(() => backend<WatchlistModel[]>("/watchlists", {}, { auth: true }), []);
}

export async function listMyLists(): Promise<UserListModel[]> {
  return quietly(() => backend<UserListModel[]>("/lists", {}, { auth: true }), []);
}

/**
 * Reads another account's public profile. Unlike the browse queries this is not
 * quiet: the profile page turns a missing account into a 404, so a swallowed
 * error would render an empty page for a user that does not exist.
 */
export async function getPublicProfile(id: number): Promise<PublicUserProfileModel> {
  return backend<PublicUserProfileModel>(`/users/${id}`, {}, { auth: false });
}

/**
 * Same read model as <see cref="getPublicProfile"/>, addressed by the username
 * that the public profile URL uses.
 */
export async function getPublicProfileByUsername(
  username: string
): Promise<PublicUserProfileModel> {
  return backend<PublicUserProfileModel>(
    `/users/by-username/${encodeURIComponent(username)}`,
    {},
    { auth: false }
  );
}

export async function listUserLists(id: number): Promise<UserListModel[]> {
  return quietly(
    () => backend<UserListModel[]>(`/users/${id}/lists`, {}, { auth: false }),
    []
  );
}

export async function listUserWatchlist(id: number): Promise<WatchlistModel[]> {
  return quietly(
    () => backend<WatchlistModel[]>(`/users/${id}/watchlists`, {}, { auth: false }),
    []
  );
}

export async function listUserReviews(id: number): Promise<ReviewModel[]> {
  return quietly(
    () => backend<ReviewModel[]>(`/users/${id}/reviews`, {}, { auth: false }),
    []
  );
}

export async function getMyProfile(
  options: { allowUnauthorized?: boolean } = {}
): Promise<UserProfileModel> {
  return backend<UserProfileModel>(
    "/users/me",
    {},
    { auth: true, allowUnauthorized: options.allowUnauthorized }
  );
}

/**
 * Uploads a locally chosen image. The API validates the size and the file
 * signature, stores it on its own volume, and returns the updated profile
 * whose `imageUrl` points at the stored file.
 */
export async function uploadProfileImage(
  formData: FormData
): Promise<UserProfileModel> {
  return backend<UserProfileModel>("/users/me/image", {
    method: "POST",
    body: formData,
  }, { auth: true, context: "action" });
}

export async function isWatched(itemId: number): Promise<boolean> {
  // Anonymous visitors have no watchlist, and `/watchlists` answers 401 for a
  // request without a token. Skip the round trip instead of logging a failure.
  if (!(await currentUser())) {
    return false;
  }

  const watchlist = await listMyWatchlist();
  return watchlist.some((entry) => entry.itemId === itemId);
}

/**
 * One page of the admin user list. Deliberately not swallowed like the browse
 * queries: an admin screen that silently shows an empty list would look like
 * "nobody has registered" instead of "the request failed".
 */
export async function listUsers(
  search?: string,
  page = 1,
  pageSize = 20
): Promise<UserPageModel> {
  const params = new URLSearchParams({
    page: String(page),
    pageSize: String(pageSize),
  });

  if (search?.trim()) {
    params.set("q", search.trim());
  }

  return backend<UserPageModel>(`/admin/users?${params}`, {}, { auth: true });
}

/**
 * Candidate posters for the administrator's item form. The provider key never
 * reaches the browser: this call runs on the server, and only the finished
 * candidates go back to the client action.
 */
export async function searchItemImages(
  categoryId: number,
  term: string
): Promise<ImageCandidateModel[]> {
  const params = new URLSearchParams({
    categoryId: String(categoryId),
    q: term.trim(),
  });

  return backend<ImageCandidateModel[]>(
    `/admin/image-search?${params}`,
    {},
    { auth: true, context: "action" }
  );
}

/**
 * The category names with an automatic poster search, exactly as the API's
 * provider registrations report them. A failed call degrades to "no automatic
 * search" instead of blocking item management: the manual URL field still works.
 */
export async function listImageSearchCategories(): Promise<string[]> {
  return quietly(
    () => backend<string[]>("/admin/image-search/categories", {}, { auth: true }),
    []
  );
}

export { PAGE_SIZE };
