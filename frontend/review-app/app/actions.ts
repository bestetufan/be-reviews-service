"use server";

import {
  AuthValidity,
  BackendJWT,
  DecodedJWT,
  User,
  UserObject,
} from "next-auth";
import { JWT } from "next-auth/jwt";
import { jwtDecode } from "jwt-decode";
import { revalidatePath } from "next/cache";
import { redirect, unstable_rethrow } from "next/navigation";

import {
  ApiError,
  backend,
  currentUser,
  getItem,
  searchItemImages,
  searchItemOptions,
  uploadProfileImage,
} from "@/lib/backend";
import {
  errorState,
  messageOf,
  successState,
  type FormState,
} from "@/lib/form-state";
import {
  MAX_IMAGE_SEARCH_LENGTH,
  MIN_IMAGE_SEARCH_LENGTH,
} from "@/lib/image-search";
import { ITEM_PICKER_MIN_TERM } from "@/lib/item-picker";
import { PASSWORD_MAX_LENGTH, PASSWORD_MIN_LENGTH } from "@/lib/password-policy";
import { profileImageError } from "@/lib/profile-image";
import { profilePath } from "@/lib/profile-path";
import { ADMIN_ROLE } from "@/lib/roles";
import type {
  CategoryModel,
  GenreManagementModel,
  ImageCandidateModel,
  ItemInput,
  ItemModel,
  ItemOptionModel,
  LoginModel,
  RegisterModel,
  ReviewInput,
  ReviewModel,
  UserListModel,
  UserPageModel,
  UserProfileModel,
} from "@/types/models";

export async function register(model: RegisterModel): Promise<FormState> {
  try {
    await backend<void>(
      "/users/register",
      {
        method: "POST",
        body: JSON.stringify(model),
      },
      { auth: false, context: "action" }
    );
  } catch (error) {
    unstable_rethrow(error);

    if (error instanceof ApiError && error.status === 429) {
      return errorState(
        "Too many sign-up attempts. Please wait a few minutes and try again.",
        error.retryAfterSeconds
      );
    }

    return errorState(
      messageOf(error, "An unknown error occurred while signing in.")
    );
  }

  return successState("Account created.");
}

function resetErrorState(error: unknown, fallback: string): FormState {
  if (error instanceof ApiError && error.status === 429) {
    return errorState(
      "Too many reset attempts. Please wait a few minutes and try again.",
      error.retryAfterSeconds
    );
  }
  return errorState(messageOf(error, fallback));
}

function actionBackend<T>(
  path: string,
  init: RequestInit = {}
): Promise<T> {
  return backend<T>(path, init, { auth: true, context: "action" });
}

/**
 * Asks the API for a reset link. The answer is the same whether or not the
 * address has an account, so the form cannot be used to find out which e-mails
 * are registered.
 */
export async function requestPasswordResetAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const email = text(formData, "email");

  if (!email) {
    return errorState("Enter the email address of your account.");
  }
  if (email.length > 320 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    return errorState("Enter a valid email address.");
  }

  try {
    await backend<void>(
      "/auth/forgot-password",
      {
        method: "POST",
        body: JSON.stringify({ email }),
      },
      { auth: false }
    );
  } catch (error) {
    unstable_rethrow(error);
    return resetErrorState(error, "The reset link could not be requested.");
  }

  return successState(
    "If an account exists for that email address, a reset link has been sent."
  );
}

/**
 * Exchanges the token from the reset link for a new password. The API answers
 * "204" without signing the user in: the next step is the sign-in form, which
 * also proves the new password works.
 */
export async function resetPasswordAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const token = text(formData, "token");
  const newPassword = String(formData.get("newPassword") ?? "");
  const confirmPassword = String(formData.get("confirmPassword") ?? "");

  if (!token) {
    return errorState(
      "This link is missing its token. Request a new reset link."
    );
  }
  if (newPassword.length < PASSWORD_MIN_LENGTH) {
    return errorState(
      `Passwords need at least ${PASSWORD_MIN_LENGTH} characters.`
    );
  }
  if (newPassword.length > PASSWORD_MAX_LENGTH) {
    return errorState(
      `Passwords are limited to ${PASSWORD_MAX_LENGTH} characters.`
    );
  }
  if (newPassword !== confirmPassword) {
    return errorState("The two passwords do not match.");
  }

  try {
    await backend<void>(
      "/auth/reset-password",
      {
        method: "POST",
        body: JSON.stringify({ token, newPassword }),
      },
      { auth: false }
    );
  } catch (error) {
    unstable_rethrow(error);
    return resetErrorState(error, "The password could not be changed.");
  }

  return successState("Your password was changed. Sign in with the new one.");
}

function verificationErrorState(error: unknown, fallback: string): FormState {
  if (error instanceof ApiError && error.status === 429) {
    return errorState(
      "Too many attempts. Please wait a few minutes and try again.",
      error.retryAfterSeconds
    );
  }
  return errorState(messageOf(error, fallback));
}

/**
 * Exchanges the token from the activation link for a confirmed address. The API
 * answers "204" and the sign-in form is the next step, which also proves the
 * account works.
 */
export async function verifyEmailAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const token = text(formData, "token");

  if (!token) {
    return errorState(
      "This link is missing its token. Request a new activation email."
    );
  }

  try {
    await backend<void>(
      "/auth/verify-email",
      {
        method: "POST",
        body: JSON.stringify({ token }),
      },
      { auth: false }
    );
  } catch (error) {
    unstable_rethrow(error);
    return verificationErrorState(
      error,
      "The email confirmation link is invalid or has expired."
    );
  }

  return successState("Your email address is confirmed. You can sign in now.");
}

/**
 * Asks the API for a new activation link. Like the reset request, the answer is
 * the same whether or not the address has an account, so the form cannot be
 * used to find out which e-mails are registered.
 */
export async function resendVerificationAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const email = text(formData, "email");

  if (!email) {
    return errorState("Enter the email address of your account.");
  }
  if (email.length > 320 || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email)) {
    return errorState("Enter a valid email address.");
  }

  try {
    await backend<void>(
      "/auth/resend-verification",
      {
        method: "POST",
        body: JSON.stringify({ email }),
      },
      { auth: false }
    );
  } catch (error) {
    unstable_rethrow(error);
    return verificationErrorState(
      error,
      "The activation link could not be requested."
    );
  }

  return successState(
    "If an account exists for that email address, a confirmation link has been sent."
  );
}

export async function login(model: LoginModel) {
  const res = await fetch(`${process.env.API_BASEURI}/users/login`, {
    method: "POST",
    body: JSON.stringify(model),
    headers: {
      "Content-Type": "application/json",
    },
  });

  if (!res.ok) {
    const error = await res.json();
    throw new Error(
      error.detail ?? "An unknown error occurred while signing in."
    );
  }

  const tokens: BackendJWT = await res.json();
  const access: DecodedJWT = jwtDecode(tokens.access_token);
  const refresh: DecodedJWT = jwtDecode(tokens.refresh_token);
  const user: UserObject = {
    // The handle is not a token claim, so the session reads it from the profile
    // once. The email local part is only a fallback for a failed profile read.
    name: (await readUsername(tokens.access_token)) ?? access.email.split("@")[0],
    email: access.email,
    // The access token carries the id as the `nameid` claim; there is no `id`
    // claim, so reading `access.id` would silently yield `undefined`.
    id: Number(access.nameid),
    role: access.role,
  };
  const validity: AuthValidity = {
    valid_until: access.exp,
    refresh_until: refresh.exp,
  };

  return {
    id: refresh.jti, // User object is forced to have a string id so use refresh token id
    tokens: tokens,
    user: user,
    validity: validity,
  } as User;
}

async function readUsername(accessToken: string): Promise<string | null> {
  try {
    const res = await fetch(`${process.env.API_BASEURI}/users/me`, {
      headers: { Authorization: `Bearer ${accessToken}` },
      cache: "no-store",
    });

    if (!res.ok) {
      return null;
    }

    const profile = (await res.json()) as UserProfileModel;
    return profile.username || null;
  } catch {
    return null;
  }
}

/**
 * Changes the public handle. The API owns the 3-20 character, format,
 * forbidden-word and 30-day cooldown rules; the form only forwards the value
 * and shows the message that comes back.
 */
export async function changeUsernameAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const username = text(formData, "username").trim();

  if (!username) {
    return errorState("Enter a username.");
  }

  try {
    await actionBackend<UserProfileModel>("/users/me/username", {
      method: "PATCH",
      body: JSON.stringify({ username }),
    });
  } catch (error) {
    return errorState(
      messageOf(error, "The username could not be changed.")
    );
  }

  revalidatePath("/", "layout");

  return successState(`Your username is now ${username}.`);
}

export async function refreshAccessToken(token: JWT): Promise<JWT> {
  try {
    const res = await fetch(`${process.env.API_BASEURI}/users/refresh`, {
      method: "POST",
      body: JSON.stringify({
        refresh_token: token.data.tokens.refresh_token,
      }),
      headers: {
        "Content-Type": "application/json",
      },
    });

    if (!res.ok) {
      return { ...token, error: "RefreshAccessTokenError" };
    }

    const tokens: BackendJWT = await res.json();
    const access: DecodedJWT = jwtDecode(tokens.access_token);
    const refresh: DecodedJWT = jwtDecode(tokens.refresh_token);

    return {
      ...token,
      data: {
        ...token.data,
        // The API signs the new pair from the stored user, so the role here can
        // differ from the one in the old token. Refresh it as well, otherwise a
        // demoted user keeps seeing the admin controls until signing out.
        user: {
          ...token.data.user,
          // Refreshing the pair does not change the handle; a rename updates it
          // through the session callback instead.
          email: access.email,
          id: Number(access.nameid),
          role: access.role,
        },
        tokens,
        validity: {
          valid_until: access.exp,
          refresh_until: refresh.exp,
        },
      },
      error: undefined,
    };
  } catch {
    return { ...token, error: "RefreshAccessTokenError" };
  }
}

function text(formData: FormData, key: string): string {
  const value = formData.get(key);
  return typeof value === "string" ? value.trim() : "";
}

function optional(formData: FormData, key: string): string | undefined {
  const value = text(formData, key);
  return value.length > 0 ? value : undefined;
}

type Parsed<T> = { ok: true; value: T } | { ok: false; message: string };

function parseItem(formData: FormData): Parsed<ItemInput> {
  const name = text(formData, "name");
  const description = optional(formData, "description");
  const categoryId = Number(text(formData, "categoryId"));
  const releaseDateInput = optional(formData, "releaseDate");
  const imageUrlInput = optional(formData, "imageUrl");
  const genreValues = formData.getAll("genres");

  if (!name) {
    return { ok: false, message: "Give the item a name." };
  }
  if (name.length > 50) {
    return { ok: false, message: "Names are limited to 50 characters." };
  }
  if (description && description.length > 200) {
    return {
      ok: false,
      message: "Descriptions are limited to 200 characters.",
    };
  }
  if (!Number.isInteger(categoryId) || categoryId <= 0) {
    return { ok: false, message: "Pick a category." };
  }
  // Each selected genre is its own form entry. A separator inside one entry
  // means the user tried to type a list into a single chip, so it is refused
  // instead of being silently split into genres the picker never showed.
  const genres: string[] = [];
  for (const entry of genreValues) {
    if (typeof entry !== "string") {
      continue;
    }

    const genre = entry.trim();

    if (!genre) {
      continue;
    }
    if (/[,;|\r\n]/.test(genre)) {
      return {
        ok: false,
        message:
          "Add one genre at a time; commas, semicolons and line breaks are not allowed.",
      };
    }
    if (genre.length > 30) {
      return {
        ok: false,
        message: "Genres are limited to 30 characters each.",
      };
    }
    if (!genres.some((existing) => existing.toLowerCase() === genre.toLowerCase())) {
      genres.push(genre);
    }
  }
  if (genres.length > 10) {
    return { ok: false, message: "An item can have at most 10 genres." };
  }
  // The API enforces the same rule. Refusing here keeps the message next to the
  // field instead of turning a paste of a `javascript:` address into a 400.
  if (imageUrlInput) {
    if (imageUrlInput.length > 500) {
      return {
        ok: false,
        message: "Image URLs are limited to 500 characters.",
      };
    }
    if (!/^https?:\/\/\S+$/i.test(imageUrlInput)) {
      return {
        ok: false,
        message: "Image URL must be an absolute http or https address.",
      };
    }
  }

  let releaseDate: string | undefined;
  if (releaseDateInput) {
    const parsedDate = new Date(`${releaseDateInput}T00:00:00.000Z`);
    if (
      !/^\d{4}-\d{2}-\d{2}$/.test(releaseDateInput) ||
      Number.isNaN(parsedDate.getTime()) ||
      parsedDate.toISOString().slice(0, 10) !== releaseDateInput
    ) {
      return { ok: false, message: "That release date is not valid." };
    }
    // The API expects a full ISO timestamp; date inputs only submit yyyy-mm-dd.
    releaseDate = parsedDate.toISOString();
  }

  return {
    ok: true,
    value: {
      name,
      description,
      categoryId,
      releaseDate,
      imageUrl: imageUrlInput,
      genres,
    },
  };
}

function validId(value: string): number | undefined {
  const id = Number(value);
  return Number.isInteger(id) && id > 0 ? id : undefined;
}

function rating(formData: FormData): number {
  const value = Number(text(formData, "rating"));
  return Number.isInteger(value) && value >= 1 && value <= 5 ? value : 0;
}

function parseReview(formData: FormData, withItem: boolean): Parsed<ReviewInput> {
  const title = text(formData, "title");
  const review = optional(formData, "review");
  const score = rating(formData);
  const itemId = Number(text(formData, "itemId"));

  if (!title) {
    return { ok: false, message: "Give your review a title." };
  }
  if (title.length > 50) {
    return { ok: false, message: "Titles are limited to 50 characters." };
  }
  if (!score) {
    return { ok: false, message: "Pick a rating between 1 and 5." };
  }
  if (review && review.length > 500) {
    return { ok: false, message: "Reviews are limited to 500 characters." };
  }
  if (withItem && (!Number.isInteger(itemId) || itemId <= 0)) {
    return { ok: false, message: "This review is missing its item." };
  }

  return {
    ok: true,
    value: { title, review, rating: score, itemId },
  };
}

export async function createReviewAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const parsed = parseReview(formData, true);
  if (!parsed.ok) {
    return errorState(parsed.message);
  }

  try {
    await actionBackend<ReviewModel>("/reviews", {
      method: "POST",
      body: JSON.stringify(parsed.value),
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The review could not be published."));
  }

  revalidatePath(`/items/${parsed.value.itemId}`);
  revalidatePath("/reviews");
  await revalidateOwnProfile();
  return successState("Review published. Thanks for sharing!");
}

export async function updateReviewAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const id = Number(text(formData, "reviewId"));
  const itemId = Number(text(formData, "itemId"));
  const parsed = parseReview(formData, false);

  if (!parsed.ok) {
    return errorState(parsed.message);
  }
  if (!Number.isInteger(id) || id <= 0) {
    return errorState("That review could not be found.");
  }

  try {
    await actionBackend<void>(`/reviews/${id}`, {
      method: "PUT",
      body: JSON.stringify(parsed.value),
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The review could not be updated."));
  }

  revalidatePath("/reviews");
  if (Number.isInteger(itemId) && itemId > 0) {
    revalidatePath(`/items/${itemId}`);
  }
  await revalidateOwnProfile();
  return successState("Review updated.");
}

export async function deleteReviewAction(formData: FormData): Promise<void> {
  const id = Number(text(formData, "reviewId"));
  const itemId = Number(text(formData, "itemId"));

  if (!Number.isInteger(id) || id <= 0) {
    return;
  }

  try {
    await actionBackend<void>(`/reviews/${id}`, { method: "DELETE" });
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not delete review:", error);
    return;
  }

  revalidatePath("/reviews");
  if (Number.isInteger(itemId) && itemId > 0) {
    revalidatePath(`/items/${itemId}`);
  }
  await revalidateOwnProfile();
}

export async function toggleWatchlistAction(formData: FormData): Promise<void> {
  const itemId = Number(text(formData, "itemId"));
  const intent = text(formData, "intent");

  if (!Number.isInteger(itemId) || itemId <= 0) {
    return;
  }

  try {
    if (intent === "remove") {
      await actionBackend<void>(`/watchlists/${itemId}`, { method: "DELETE" });
    } else {
      await actionBackend<void>("/watchlists", {
        method: "POST",
        body: JSON.stringify({ itemId }),
      });
    }
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not change the watchlist:", error);
    return;
  }

  revalidatePath("/watchlist");
  revalidatePath("/");
  revalidatePath(`/items/${itemId}`);
  await revalidateOwnProfile();
}

async function revalidateOwnProfile(): Promise<void> {
  const user = await currentUser();

  if (user) {
    const profile = profilePath(user.name);
    revalidatePath(profile);
    revalidatePath(`${profile}/lists`);
    revalidatePath(`${profile}/watchlist`);
    revalidatePath(`${profile}/reviews`);
  }
}

/**
 * Deletes one of the caller's lists and refreshes the screens that show it.
 * Both the list manager and the delete button on a list card call this, so a
 * list removed from either place disappears everywhere.
 */
export async function deleteListAction(formData: FormData): Promise<void> {
  const listId = validId(text(formData, "listId"));

  if (!listId) {
    return;
  }

  try {
    await actionBackend<void>(`/lists/${listId}`, { method: "DELETE" });
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not delete list:", error);
    return;
  }

  revalidatePath("/lists");
  revalidatePath("/lists/[listId]", "page");
  revalidatePath("/[username]/lists/[listId]", "page");
  await revalidateOwnProfile();
}

/**
 * One form manages the whole lifecycle of a user-defined list: create, rename
 * and delete. The intent comes from the submitted button, like the category
 * form, so the page needs a single form instead of three.
 */
export async function manageListAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const intent = text(formData, "intent");
  if (!["create", "update", "delete"].includes(intent)) {
    return errorState("Choose a list action.");
  }

  const listId = validId(text(formData, "listId"));

  if (intent === "delete") {
    if (!listId) {
      return errorState("Choose a list to delete.");
    }

    try {
      await actionBackend<void>(`/lists/${listId}`, { method: "DELETE" });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The list could not be deleted."));
    }

    revalidatePath("/lists");
    revalidatePath("/lists/[listId]", "page");
    revalidatePath("/[username]/lists/[listId]", "page");
    await revalidateOwnProfile();
    return successState("List deleted.");
  }

  const name = text(formData, "name");
  if (!name) {
    return errorState("Give your list a name.");
  }
  if (name.length > 100) {
    return errorState("List names are limited to 100 characters.");
  }

  try {
    if (intent === "create") {
      await actionBackend<UserListModel>("/lists", {
        method: "POST",
        body: JSON.stringify({ name }),
      });
    } else {
      if (!listId) {
        return errorState("Choose a list to rename.");
      }

      await actionBackend<void>(`/lists/${listId}`, {
        method: "PUT",
        body: JSON.stringify({ name }),
      });
    }
  } catch (error) {
    unstable_rethrow(error);
    return errorState(
      messageOf(
        error,
        intent === "create"
          ? "The list could not be created."
          : "The list could not be renamed."
      )
    );
  }

  revalidatePath("/lists");
  revalidatePath("/lists/[listId]", "page");
  revalidatePath("/[username]/lists/[listId]", "page");
  await revalidateOwnProfile();
  return successState(intent === "create" ? "List created." : "List renamed.");
}

/**
 * Adds or removes an item from one of the caller's lists. The item page and the
 * list manager both submit this action, so the two entry points cannot drift.
 */
export async function toggleListItemAction(formData: FormData): Promise<void> {
  const listId = validId(text(formData, "listId"));
  const itemId = Number(text(formData, "itemId"));
  const intent = text(formData, "intent");

  if (!listId || !Number.isInteger(itemId) || itemId <= 0) {
    return;
  }

  try {
    if (intent === "remove") {
      await actionBackend<void>(`/lists/${listId}/items/${itemId}`, {
        method: "DELETE",
      });
    } else {
      await actionBackend<void>(`/lists/${listId}/items`, {
        method: "POST",
        body: JSON.stringify({ itemId }),
      });
    }
  } catch (error) {
    unstable_rethrow(error);
    console.error("Could not change the list:", error);
    return;
  }

  revalidatePath("/lists");
  revalidatePath("/lists/[listId]", "page");
  revalidatePath(`/items/${itemId}`);
  revalidatePath("/[username]/lists/[listId]", "page");
  await revalidateOwnProfile();
}

/**
 * A profile photo can only be set by uploading an image file. Removing an
 * existing photo is a separate action so an empty upload never clears it.
 */
export async function saveProfilePhotoAction(
  previous: FormState,
  formData: FormData
): Promise<FormState> {
  const file = formData.get("file");

  if (!(file instanceof File) || file.size === 0) {
    return errorState("Choose an image to upload.");
  }

  const validation = profileImageError(file);
  if (validation) {
    return errorState(validation);
  }

  const body = new FormData();
  body.set("file", file);

  try {
    await uploadProfileImage(body);
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The profile photo could not be uploaded."));
  }

  revalidatePath("/preferences");
  await revalidateOwnProfile();
  return successState("Profile photo updated.");
}

export async function removeProfilePhotoAction(): Promise<FormState> {
  try {
    await actionBackend<UserProfileModel>("/users/me/image", {
      method: "DELETE",
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(
      messageOf(error, "The profile photo could not be removed.")
    );
  }

  revalidatePath("/preferences");
  await revalidateOwnProfile();
  return successState("Profile photo removed.");
}

export async function manageItemAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const intent = text(formData, "intent");
  if (!["create", "update", "delete"].includes(intent)) {
    return errorState("Choose an item action.");
  }

  if (intent === "create") {
    const parsed = parseItem(formData);
    if (!parsed.ok) {
      return errorState(parsed.message);
    }

    try {
      await actionBackend<ItemModel>("/items", {
        method: "POST",
        body: JSON.stringify(parsed.value),
      });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The item could not be created."));
    }

    revalidatePath("/");
    revalidatePath("/admin");
    revalidatePath("/admin/items");
    return successState("Item created.");
  }

  const itemId = validId(text(formData, "itemId"));
  if (!itemId) {
    return errorState("Choose an existing item first.");
  }

  if (intent === "delete") {
    try {
      await actionBackend<void>(`/items/${itemId}`, { method: "DELETE" });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The item could not be deleted."));
    }

    revalidatePath("/");
    revalidatePath("/admin");
    revalidatePath("/admin/items");
    revalidatePath(`/items/${itemId}`);
    // The item no longer exists, so the edit page would answer 404 on the
    // refresh that follows the action. Return to the create page instead.
    redirect("/admin/items");
  }

  const parsed = parseItem(formData);
  if (!parsed.ok) {
    return errorState(parsed.message);
  }

  try {
    await actionBackend<void>(`/items/${itemId}`, {
      method: "PUT",
      body: JSON.stringify(parsed.value),
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The item could not be updated."));
  }

  revalidatePath("/");
  revalidatePath("/admin");
  revalidatePath("/admin/items");
  revalidatePath(`/items/${itemId}`);
  revalidatePath(`/admin/items/${itemId}`);
  return successState("Item updated.");
}

export type ImageSearchActionResult =
  | { status: "ok"; candidates: ImageCandidateModel[] }
  | { status: "error"; message: string };

/**
 * Asks the API for candidate posters. The API owns the provider selection and
 * the cache; this action only repeats the input bounds so an obvious mistake
 * never leaves the server, and turns a failed request into a sentence the form
 * can show instead of an unhandled rejection.
 */
export async function searchImagesAction(
  categoryId: number,
  term: string
): Promise<ImageSearchActionResult> {
  const query = term.trim();

  if (!Number.isInteger(categoryId) || categoryId <= 0) {
    return { status: "error", message: "Pick a category first." };
  }
  if (query.length < MIN_IMAGE_SEARCH_LENGTH) {
    return { status: "error", message: "Type at least two characters." };
  }
  if (query.length > MAX_IMAGE_SEARCH_LENGTH) {
    return {
      status: "error",
      message: "Search terms are limited to 100 characters.",
    };
  }

  try {
    return {
      status: "ok",
      candidates: await searchItemImages(categoryId, query),
    };
  } catch (error) {
    unstable_rethrow(error);
    return {
      status: "error",
      message: messageOf(error, "The image search could not be completed."),
    };
  }
}

export type ItemOptionSearchResult =
  | { status: "ok"; options: ItemOptionModel[] }
  | { status: "error"; message: string };

/**
 * The picker's search. The API already refuses a term shorter than two
 * characters; repeating the bound here keeps the round trip off the wire and
 * turns a failed request into a sentence the picker can show with a retry.
 */
export async function searchItemOptionsAction(
  term: string
): Promise<ItemOptionSearchResult> {
  const query = term.trim();

  if (query.length < ITEM_PICKER_MIN_TERM) {
    return { status: "ok", options: [] };
  }

  try {
    return { status: "ok", options: await searchItemOptions(query) };
  } catch (error) {
    unstable_rethrow(error);
    return {
      status: "error",
      message: messageOf(error, "The item search could not be completed."),
    };
  }
}

export type ItemLoadResult =
  | { status: "ok"; item: ItemModel }
  | { status: "error"; message: string };

/**
 * Loads every field of one item for the edit form. The picker carries only the
 * id, so the form asks for the rest once a choice is made instead of holding
 * the whole catalogue in the page.
 */
export async function getItemForEditAction(id: number): Promise<ItemLoadResult> {
  if (!Number.isInteger(id) || id <= 0) {
    return { status: "error", message: "That item could not be found." };
  }

  try {
    return { status: "ok", item: await getItem(id) };
  } catch (error) {
    unstable_rethrow(error);
    return {
      status: "error",
      message: messageOf(error, "The item could not be loaded."),
    };
  }
}

export async function manageCategoryAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const intent = text(formData, "intent");
  if (!["create", "update", "delete"].includes(intent)) {
    return errorState("Choose a category action.");
  }

  if (intent === "create") {
    const name = text(formData, "name");
    if (!name) {
      return errorState("Give the category a name.");
    }
    if (name.length > 50) {
      return errorState("Category names are limited to 50 characters.");
    }

    try {
      await actionBackend<CategoryModel>("/categories", {
        method: "POST",
        body: JSON.stringify({ name }),
      });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The category could not be created."));
    }

    revalidatePath("/");
    revalidatePath("/admin");
    revalidatePath("/admin/items");
    return successState("Category created.");
  }

  const categoryId = validId(text(formData, "categoryId"));
  if (!categoryId) {
    return errorState("Choose an existing category first.");
  }

  if (intent === "delete") {
    try {
      await actionBackend<void>(`/categories/${categoryId}`, { method: "DELETE" });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The category could not be deleted."));
    }

    revalidatePath("/");
    revalidatePath("/admin");
    revalidatePath("/admin/items");
    return successState("Category deleted.");
  }

  const name = text(formData, "name");
  if (!name) {
    return errorState("Give the category a name.");
  }
  if (name.length > 50) {
    return errorState("Category names are limited to 50 characters.");
  }

  try {
    await actionBackend<void>(`/categories/${categoryId}`, {
      method: "PUT",
      body: JSON.stringify({ name }),
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The category could not be updated."));
  }

  revalidatePath("/");
  revalidatePath("/admin");
  revalidatePath("/admin/items");
  return successState("Category updated.");
}

export async function manageGenreAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const intent = text(formData, "intent");
  if (!["create", "update", "delete"].includes(intent)) {
    return errorState("Choose a genre action.");
  }

  if (intent === "create") {
    const name = text(formData, "name");
    if (!name) {
      return errorState("Give the genre a name.");
    }
    if (name.length > 30) {
      return errorState("Genre names are limited to 30 characters.");
    }

    try {
      await actionBackend<GenreManagementModel>("/genres", {
        method: "POST",
        body: JSON.stringify({ name }),
      });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The genre could not be created."));
    }

    revalidatePath("/genres");
    revalidatePath("/admin/genres");
    revalidatePath("/admin/items");
    return successState("Genre created.");
  }

  const genreId = validId(text(formData, "genreId"));
  if (!genreId) {
    return errorState("Choose an existing genre first.");
  }

  if (intent === "delete") {
    try {
      await actionBackend<void>(`/genres/${genreId}`, { method: "DELETE" });
    } catch (error) {
      unstable_rethrow(error);
      return errorState(messageOf(error, "The genre could not be deleted."));
    }

    revalidatePath("/genres");
    revalidatePath("/admin/genres");
    revalidatePath("/admin/items");
    return successState("Genre deleted.");
  }

  const name = text(formData, "name");
  if (!name) {
    return errorState("Give the genre a name.");
  }
  if (name.length > 30) {
    return errorState("Genre names are limited to 30 characters.");
  }

  try {
    await actionBackend<void>(`/genres/${genreId}`, {
      method: "PUT",
      body: JSON.stringify({ name }),
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The genre could not be updated."));
  }

  revalidatePath("/genres");
  revalidatePath("/admin/genres");
  revalidatePath("/admin/items");
  return successState("Genre updated.");
}

export async function updateUserRoleAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const userId = Number(text(formData, "userId"));
  const role = text(formData, "role");

  if (!Number.isInteger(userId) || userId <= 0) {
    return errorState("That account could not be found.");
  }
  if (role !== ADMIN_ROLE && role !== "User") {
    return errorState("Pick a role.");
  }

  try {
    await actionBackend<void>(`/admin/users/${userId}/role`, {
      method: "PUT",
      body: JSON.stringify({ role }),
    });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The role could not be changed."));
  }

  revalidatePath("/admin/users");
  return successState(`Saved. ${role} it is.`);
}

/**
 * Deletes the signed-in account. The current password is required, and a wrong
 * password is a normal 401 from the API that belongs in the form, not the
 * expired-session redirect.
 */
export async function deleteAccountAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const password = text(formData, "password");

  if (!password) {
    return errorState("Enter your password.");
  }

  try {
    await backend<void>(
      "/users/me",
      {
        method: "DELETE",
        body: JSON.stringify({ password }),
      },
      { auth: true, context: "action", allowUnauthorized: true }
    );
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "Your account could not be deleted."));
  }

  return successState("Your account was deleted.");
}

/**
 * Removes another account from the People screen. When the deleted row was the
 * last one on the page, the list is replaced by the previous page instead of an
 * empty slice next to a fresh total count.
 */
export async function deleteUserAction(
  _previous: FormState,
  formData: FormData
): Promise<FormState> {
  const userId = Number(text(formData, "userId"));
  const page = Math.max(1, Number(text(formData, "page")) || 1);
  const search = text(formData, "q");

  if (!Number.isInteger(userId) || userId <= 0) {
    return errorState("That account could not be found.");
  }

  try {
    await actionBackend<void>(`/users/${userId}`, { method: "DELETE" });
  } catch (error) {
    unstable_rethrow(error);
    return errorState(messageOf(error, "The account could not be deleted."));
  }

  revalidatePath("/admin/users");

  if (page > 1) {
    try {
      const params = new URLSearchParams({
        page: String(page),
        pageSize: "20",
      });
      if (search) {
        params.set("q", search);
      }

      const remaining = await actionBackend<UserPageModel>(
        `/admin/users?${params}`
      );

      if (remaining.items.length === 0) {
        const previousParams = new URLSearchParams();
        if (search) {
          previousParams.set("q", search);
        }
        if (page - 1 > 1) {
          previousParams.set("page", String(page - 1));
        }

        const query = previousParams.toString();
        redirect(`/admin/users${query ? `?${query}` : ""}`);
      }
    } catch (error) {
      // The deletion already succeeded. A failed refresh must not turn it into
      // an error, but a redirect still has to travel to Next.js.
      unstable_rethrow(error);
      console.error("Could not reload the user list:", error);
    }
  }

  return successState("Account deleted.");
}
