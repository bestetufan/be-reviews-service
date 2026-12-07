# Architecture

## System
ReviewService is a .NET 10 ASP.NET Core API with PostgreSQL persistence and a Next.js 16 frontend; browser-facing data access is performed by server-side frontend code through the API.

## Layers
- **API:** HTTP endpoints, authentication/authorization, and `ProblemDetails`.
- **Application / Handlers:** use cases, business rules, models, and repository/service ports.
- **Infrastructure:** EF Core/Npgsql persistence, authentication services, email queues, and external image providers.
- **Domain:** entities, roles, and domain exceptions.
- **Dependencies:** `API -> Application -> Domain`; `Infrastructure -> Application + Domain`.

## Data model
| Table | Main fields and constraints |
| --- | --- |
| `user` | Username and lowercase Email are unique; PasswordHash, Role, SecurityStamp, optional ImageUrl, optional DeletedAt tombstone. |
| `category` | Name is unique; category deletion is restricted while items reference it. |
| `item` | Name is unique per category; Description (200 chars), optional ImageUrl (500 chars), ReleaseDate, and CategoryId; stored SearchVector and GIN full-text/trigram indexes on normalized Name. |
| `genre` | Shared catalogue of genre names; `NormalizedName` is unique and case-/accent-insensitive. |
| `item_genre` | Join rows between `item` and `genre`; the composite key is (ItemId, GenreId) and `Position` keeps the administrator's order; item deletion cascades, while genre deletion is restricted until unused. Category/genre membership is derived from each item's category and genre links. |
| `review` | Title, Review column, Rating (1–5), UserId and ItemId; item deletion cascades, but account deletion retains the tombstoned user row and its reviews. |
| `watchlist` | UserId and ItemId have a unique composite index; item deletion cascades, while account tombstoning explicitly removes watchlist rows. |
| `user_list` | A user-defined list: Name (100 chars), UserId; (UserId, Name) is unique; account tombstoning explicitly removes the user's lists. |
| `user_list_item` | (UserListId, ItemId) is unique; list and item deletion cascade; account tombstoning explicitly removes the user's list entries. |
| `password_resets` | UserId, unique TokenHash, ExpiresAt, nullable UsedAt; account tombstoning explicitly removes reset rows while retaining the user row. |
| `email_verification_tokens` | UserId, unique TokenHash, ExpiresAt, nullable UsedAt; account tombstoning explicitly removes verification rows while retaining the user row. |

## API endpoints
| Method | Path | Authorization | Purpose |
| --- | --- | --- | --- |
| POST | `/users/register` | Anonymous | Register an account. |
| POST | `/users/login` | Anonymous | Issue access and refresh tokens. |
| POST | `/users/refresh` | Anonymous | Exchange a refresh JWT for a new pair. |
| GET | `/users/me` | Bearer | Read the current profile. |
| PATCH | `/users/me/username` | Bearer | Change the public username handle (30-day cooldown). |
| POST | `/users/me/image` | Bearer | Upload a profile image. |
| DELETE | `/users/me/image` | Bearer | Remove the current profile image. |
| DELETE | `/users/me` | Bearer | Delete the current account; the body repeats the password. |
| DELETE | `/users/{id}` | Admin | Delete another account. |
| GET | `/reviews` | Bearer | List the current user's reviews. |
| GET | `/watchlists` | Bearer | List the current user's watchlist. |
| GET | `/users/{id}` | Anonymous | Read a public profile (never the e-mail address). |
| GET | `/users/search` | Anonymous | Search public profiles by username. |
| GET | `/users/by-username/{username}` | Anonymous | Read a public profile by its username. |
| GET | `/users/{id}/lists` | Anonymous | List a user's public lists with their entries. |
| GET | `/users/{id}/watchlists` | Anonymous | List a user's public watchlist. |
| GET | `/users/{id}/reviews` | Anonymous | List a user's public reviews. |
| GET | `/lists` | Bearer | List the current user's own lists. |
| POST | `/lists` | Bearer | Create a list. |
| PUT, DELETE | `/lists/{id}` | Bearer | Rename or delete an owned list. |
| POST | `/lists/{id}/items` | Bearer | Add an item to an owned list. |
| DELETE | `/lists/{id}/items/{itemId}` | Bearer | Remove an item from an owned list. |
| GET | `/categories` | Anonymous | List categories. |
| GET | `/categories/{id}` | Bearer | Read a category. |
| GET | `/categories/{id}/items` | Bearer | List items in a category. |
| POST | `/categories` | Admin | Create a category. |
| PUT, DELETE | `/categories/{id}` | Admin | Update or delete a category. |
| GET | `/items` | Anonymous | Search or page through items; optional `categoryId` and `genre`. |
| GET | `/items/count` | Anonymous | Count matching items; the same filters as `/items`. |
| GET | `/items/genres` | Anonymous | List distinct genre names in use, optionally narrowed by `categoryId`. |
| GET | `/genres` | Anonymous | List the full genre catalogue (`id`, `name`) for the admin picker. |
| GET | `/genres/manage`, `/genres/manage/{id}` | Admin | List genres with item usage counts or read one management entry. |
| POST | `/genres` | Admin | Create a genre; normalized name conflicts return 409. |
| PUT, DELETE | `/genres/{id}` | Admin | Rename a genre or delete it only when no items use it. |
| GET | `/items/{id}` | Anonymous | Read item details. |
| GET | `/items/{id}/reviews` | Anonymous | List an item's reviews. |
| POST | `/items` | Admin | Create an item. |
| PUT, DELETE | `/items/{id}` | Admin | Update or delete an item. |
| GET | `/reviews/{id}` | Anonymous | Read a review. |
| POST | `/reviews` | Bearer | Create a review. |
| PUT, DELETE | `/reviews/{id}` | Bearer | Update or delete a review. |
| POST | `/watchlists` | Bearer | Add an item to the current user's watchlist. |
| DELETE | `/watchlists/{itemId}` | Bearer | Remove an item from the current user's watchlist. |
| GET | `/admin/users` | Admin | Search and page users with `q`, `page` (default 1), and `pageSize` (default 20, maximum 50); returns `items`, `totalCount`, `page`, and `pageSize`. |
| PUT | `/admin/users/{id}/role` | Admin | Change a user's role. |
| GET | `/admin/image-search` | Admin | Search supported image providers. |
| GET | `/admin/image-search/categories` | Admin | List categories with image providers. |
| POST | `/auth/forgot-password` | Anonymous, rate-limited | Queue a password-reset request. |
| POST | `/auth/reset-password` | Anonymous, rate-limited | Consume a reset token and change a password. |
| POST | `/auth/verify-email` | Anonymous, rate-limited | Consume an activation token and confirm an address. |
| POST | `/auth/resend-verification` | Anonymous, rate-limited | Queue another activation link for an address. |

## Authentication
- `/users/login` accepts only the e-mail address; it is matched case-insensitively and an unknown address and a wrong password share one generic error.
- Registration collects only the e-mail address and password. The username handle is generated from the address local part and made unique with a numeric suffix; the user can change it later.
- Usernames are 3–20 characters, start with a letter, then contain letters, digits or underscores. Reserved route names are refused. Matching is case-insensitive.
- `PATCH /users/me/username` enforces a 30-day cooldown through `UsernameChangedAt`; a newly registered account has no timestamp, so its first change is free.
- A correct password for an unconfirmed address answers `403` with a fixed message instead of a token pair; the client offers the activation mail again.
- Access JWTs expire after 1 hour (`Jwt:AccessTokenMinutes`, default 60); refresh JWTs expire after 7 days and carry distinct `token_type` claims.
- Tokens identify the account by its immutable id (`nameid`/`sub`) and carry the role; the changeable username is not a claim.
- Each authenticated request checks the access token's stamp against the stored stamp; refresh also checks it.
- Password reset, actual role changes, and account deletion rotate SecurityStamp, invalidating older access and refresh tokens.
- Roles are `User` and `Admin`; catalogue writes and `/admin/*` endpoints require `Admin`.
- `Admin:Usernames` promotes configured accounts at startup; refresh reads the current role.
- Sign-out clears the frontend cookie; a copied stateless refresh token remains usable until expiry or stamp rotation.

## Account deletion
- A deletion never removes the row: it writes a tombstone (`Email` becomes `deleted-<id>@example.invalid`, `Username` becomes `deleted_<id>`, the password hash is emptied and `DeletedAt` is set) so reviews keep their author.
- The tombstone rotates SecurityStamp; because each authenticated request checks the stored stamp, an access token issued before deletion is rejected immediately.
- The tombstone clears `ImageUrl`; a local profile photo file is deleted after the transaction commits, and no file is deleted for an external URL.
- Watchlist, user-list, list-item, password-reset and e-mail-verification rows are removed in the same transaction; reviews are untouched.
- `DELETE /users/me` asks for the current password and answers `401` without changing anything when it is wrong. `DELETE /users/{id}` is administrator-only and takes no password.
- An administrator cannot delete the account it is signed in with, whichever endpoint is used (`409`).
- A tombstoned account is treated as missing by sign-in, profiles, user search, the admin listing, reset/activation lookups and refresh. Review responses set `ReviewViewModel.IsDeleted` and use the API label "Deleted user"; the frontend shows the same label without a profile link.
- The `deleted_` handle prefix is reserved, so a later registration cannot claim a tombstone's handle.

## Password reset
- `POST /auth/forgot-password` accepts an address and immediately queues the request; known and unknown addresses receive the same `200` response.
- A background worker normalizes the address, applies `PasswordReset:EmailHourlyLimit` (default 3 per address per hour), and queues mail only for a matching account.
- Tokens use 32 random bytes encoded as base64url; only the lowercase hexadecimal SHA-256 hash is stored in `password_resets`.
- Links expire after `PasswordReset:TokenLifetimeMinutes` (30); issuing a new link invalidates prior unused links.
- Reset passwords follow the 8–64 character policy.
- Consumption is an atomic conditional update requiring an unused, unexpired token; password and SecurityStamp changes share its transaction.
- Unknown, expired, and used tokens return the same `400`; concurrent use allows only one successful reset.
- Success returns `204` without signing in; a separate notification email is queued.
- `EmailDispatchBackgroundService` sends queued mail; configured SMTP uses MailKit through `MailKitEmailSender`, with `ConsoleEmailSender` as the Development fallback when no SMTP host is set.
- Both endpoints use the per-IP `RateLimiting` policy (default 5 requests per 900 seconds), separate from the per-address mail limit.

## Email activation
- Registration stores the account with `IsEmailConfirmed = false` and immediately queues an activation mail; the sign-in refuses the account until the link is used.
- `POST /auth/verify-email` consumes a token and sets `IsEmailConfirmed` in one transaction; unknown, expired and used tokens all answer the same `400`.
- `POST /auth/resend-verification` accepts an address and immediately queues the request; known, unknown and already-confirmed addresses receive the same `200` response.
- A background worker normalizes the address, applies `EmailVerification:EmailHourlyLimit` (default 3 per address per hour), and queues mail only for an unconfirmed account.
- Tokens follow the reset scheme: 32 random bytes encoded as base64url, with only the lowercase hexadecimal SHA-256 hash stored in `email_verification_tokens` and looked up through its unique `TokenHash` index. bcrypt is never used for these tokens.
- Links expire after `EmailVerification:TokenLifetimeMinutes` (1440); issuing a new link invalidates prior unused links.
- Both activation endpoints use the per-IP `email-verification` rate-limit policy, separate from the password-reset budget.

## Catalogue search and filters
- `/items?search=` combines full-text search (`websearch_to_tsquery('simple', immutable_normalize(term))`) with a `pg_trgm` word-similarity fallback; the per-transaction threshold is 0.5, so a typo still reaches a name.
- A multi-word term must match every word: the fallback compares each word of the term against the name (`regexp_split_to_table` + `<%`), so `kill bill` no longer returns every item that shares the word `kill`, while `kill bil` still reaches *Kill Bill*.
- Genres are rows in `genre` joined to items through `item_genre`; an item carries at most 10 genres of 30 characters each, duplicates collapsed case-/accent-insensitively, and `item_genre.Position` preserves the administrator's order. The filter compares `genre.Name` through `immutable_normalize`, so it ignores case and Turkish diacritics, and `/items/genres` returns the distinct names in use for the filter UI.
- `/users/search?search=` matches a normalized username prefix or trigram similarity and returns only the public profile shape; it is anonymous and empty for a blank term.
- Category deletion asks `AnyByCategoryIdAsync` rather than counting items: the message reports that items exist, never how many.

## Frontend
- `app/` contains App Router pages; `components/` holds reusable UI; `lib/` contains server-side API, auth, and list helpers; `types/` holds frontend types.
- `app/actions.ts` handles writes; `lib/backend.ts` performs server-side API calls and attaches the session token.
- Client components do not call the backend API directly.
- `proxy.ts` protects `/lists`, `/reviews`, `/watchlist`, `/profile`, `/preferences`, and `/admin`; a signed-out visitor is redirected to `/`.
- Public profiles live at `/[username]`: the owner sees three lists (newest with items), up to six watchlist posters in one row, and the three newest reviews, each with "View all" when more exist. Review previews show the reviewed item's poster and name. On your own profile, "View all" opens `/lists`, `/watchlist`, or `/reviews`; on someone else's profile it opens the public collection pages. `/lists/[listId]` opens one of the signed-in user's lists. `/[username]/lists`, `/[username]/watchlist`, and `/[username]/reviews` show another user's collections, and `/[username]/lists/[listId]` opens one public list with a back link that reads "Your lists" for the owner. `/profile` redirects to the signed-in account's username profile. The header shows the signed-in username as a menu with Preferences and Sign out instead of separate Profile and Sign out entries.
- `/reviews` and `/watchlist` default to newest-first and show nine reviews or twelve watchlist entries at a time, appending the next batch as the reader reaches the bottom. Their toolbar combines an independent search box, sort control, and filter panel, so search, filter, or both can be applied together; `/[username]/reviews` and `/[username]/watchlist` offer the same search over another user's collection.
- The home page carries `search`, `categoryId`, and repeated `genre` values in the
  URL; selected genres are ORed, category changes keep only genres offered by
  the new category, and counts and pagination use the same filters. Category
  and genre pills keep the live search term, and the genre list comes from
  `/items/genres` for the selected category. A search also renders a "People"
  section above the items with the matching public profiles.
- The admin item form picks genres through a searchable multi-select: selected genres are chips, an existing catalogue entry is found by typing, and a new name is created on save unless its case-/accent-insensitive normalized name already exists. Each chip submits its own `genres` entry; a comma, semicolon, pipe, or line break inside one entry is refused rather than split, and the create/update action enforces the same bounds as the API. The admin panel also manages genres and displays usage counts; the item page shows genre chips below the description and links each one to the filtered catalogue.
- The People admin page shows accounts in compact rows with search and pagination; an administrator can save another user's role or delete that account, while their own row has a disabled role selector and no Save or Delete action.
- `/lists` keeps the create/rename/delete form hidden behind "Manage your lists" and closes it after every successful action; each card shows the list name and up to six posters, and clicking the card opens the list. The owner also gets a delete button in the bottom-right corner.
- Every delete action (review, list, item, category, genre) asks for confirmation in an in-app dialog instead of `window.confirm`.
- On `/preferences` the owner uploads a profile photo and changes the username with a separate form; a Delete account card lets the owner begin account deletion. The profile page itself is read-only.
- Reviewer names and avatars link to the author's public profile unless the author is deleted, in which case "Deleted user" is shown without a profile link.
- Sign-in and registration forms collect an e-mail address and password; the username is a generated, changeable handle that doubles as the profile path.
- Username changes reject top-level route names (`lists`, `admin`, `preferences`, …), because the handle is also the profile path.
- Item pages order the actions as watchlist, "Write a review", then "Add to list"; catalogue cards carry a `+` control in the corner that opens the same list picker.
- An authenticated server-action 401 triggers one refresh and one retry; failure clears auth cookies and redirects to `/login?reason=expired`.
- A render-time 401 goes to `/session-expired`, which attempts refresh and otherwise clears cookies and redirects to `/login?reason=expired`.
