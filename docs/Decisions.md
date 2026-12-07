# Decisions

## Empty-database initialization
Development startup migrates and seeds only when the database has no tables. Existing databases are changed only by an explicitly authorized migration command.

## Password hashing
Passwords use bcrypt (`EnhancedHashPassword`); the project is not live, so no legacy hash transition code remains.

## Password-reset tokens
Only the SHA-256 hash of a reset token is stored, and token use is consumed conditionally in the password-update transaction. A database leak cannot replay a token, and concurrent resets cannot consume it twice.

## Password-reset privacy
Forgot-password requests return the same status and message for known and unknown addresses. This prevents account enumeration.

## Session revocation
Access-token validation and refresh compare the token's `SecurityStamp` with the stored value. Password resets, actual role changes and account deletion rotate the stamp, invalidating previously issued tokens without waiting for expiry.

## Account deletion
Account deletion keeps the user row as a tombstone so reviews retain their author and future references can remain stable; hard deletion was rejected for that reason. A conventional soft-delete design was not used because global query filters and unique email/username indexes add ongoing complexity. Queries explicitly filter `DeletedAt`, while replacing the e-mail and username with tombstone values releases their unique-index values.

## Token lifetimes
Access tokens last one hour and refresh tokens last seven days. The shorter access lifetime limits exposure, while refresh tokens let active users continue without signing in again every hour.

## Administrator self-deletion
An administrator cannot delete the account currently used to authorize the request. This prevents an admin action from removing its own authorization context mid-request.

## Username history and old-handle redirects
The application does not keep a `username_history` table or redirect previous profile handles. Usernames are treated as the current public handle, avoiding a separate history store and alias-resolution behavior.

## Admin user listing
The admin user list is searchable and paginated rather than loading every account at once. This keeps the response and UI manageable as the number of accounts grows.

## Email uniqueness
Emails are trimmed and lowercased before storage and lookup, with a `lower("Email")` unique index. This prevents case variants and concurrent registrations from creating duplicate addresses, and the sign-in uses the same case-insensitive comparison.

## Username handle
Sign-in is e-mail only, so registration derives a username from the address local part and retries with a numeric suffix when the handle is taken. The username is a changeable public handle: `PATCH /users/me/username` enforces 3–20 characters, a leading letter, letters/digits/underscores, reserved route names, and a 30-day cooldown from `UsernameChangedAt`. A `lower("Username")` unique index is the final race authority, and the JWT carries only the immutable user id, not the handle.

## Queued email
Password-reset work and outbound delivery run in background queues. The request response does not wait on account lookup or SMTP, preserving the neutral response and avoiding mail-server latency leaks. The bounded queue drops new messages when full; a drop is logged at `Warning` with the flow and capacity, never the address.

## Reset rate limits
Anonymous credential endpoints — password reset, email verification, resend and registration — each use their own per-IP fixed window (5 requests per 900 seconds) alongside a per-address mail budget. A rejected request carries `Retry-After`, and the form stays disabled for that long.
Per-email throttling with `429` (package B) is intentionally deferred due to low traffic. When the hourly email budget is exceeded, the user still receives a silent `200` and the event is logged with the flow, hashed recipient, window and limit.
Revisit if "email not received" complaints increase, dropped requests grow in the logs, we move to multiple instances, or abuse is suspected.

## First administrator
`Admin:Usernames` promotes configured accounts at startup because the admin-only API cannot create the first administrator. Promotion is reapplied on every start.

## Email activation
Registration creates the account unconfirmed and mails a link; the sign-in refuses an unconfirmed address with `403`. The token follows the password-reset scheme — 32 random bytes, only the SHA-256 hash stored and looked up by `TokenHash` — so a database leak cannot replay it and bcrypt is not involved. The migration marks existing accounts confirmed, so the new check cannot lock out current users. The demo account is seeded confirmed because nobody reads its mailbox. Resending follows the same background queue as the reset request, with its own hourly budget and per-IP window, separate from verification attempts.

## Development email sender
`ConsoleEmailSender` is available only in Development; configured SMTP uses `MailKitEmailSender`. This prevents production reset and activation links from being written to application logs. `SmtpSettings` takes `Host`, `Port`, `Username`, `Password`, `UseSsl`, `FromAddress` and `FromName` from the `Smtp` section; Development points at Mailpit, and an empty username skips authentication.

## Delete constraints
`item.CategoryId` remains `RESTRICT`, while review and watchlist item references remain `CASCADE`. Category deletion must preserve its conflict behavior, and item deletion relies on the child rows cascading.

## Item name uniqueness
An item name is unique per category, not across the catalogue: `The Walking Dead` can exist as a game and as a series. The use-case check and the composite unique index use the same case-insensitive rule, so a concurrent insert still answers 409 instead of creating a duplicate inside one category.

## Multi-word item search
The search combines full-text search with a `pg_trgm` word-similarity fallback, and a multi-word term additionally has to match every one of its words. Without that rule the fallback compares the phrase with its best extent inside the name, so `kill bill` returned every item that merely contained `kill`. Each word is still compared with the typo tolerance of `<%`, so `kill bil` reaches `Kill Bill`; a single word keeps the old behavior. The comparison uses the same `immutable_normalize` and the per-transaction threshold of 0.5 as the rest of the search.

## Item genres
Genres are a shared catalogue: a `genre` row per normalized name (case- and accent-insensitive) joined to items through `item_genre`, whose composite key is (ItemId, GenreId) and whose `Position` keeps the administrator's order. Category/genre membership is derived from each item's category and genre links; there is no category/genre relation table. The API accepts and returns genre names as `string[]`, and the create/update handlers resolve each name to its row, creating missing ones. A typed item-form name reuses an existing normalized genre when possible; otherwise it creates that genre on save. The API bounds the list (10 entries of 30 characters) and collapses normalized duplicates; a comma, semicolon, pipe, or line break inside one entry is refused instead of guessed at. The filter and the distinct-genre endpoint compare `genre.Name` through `immutable_normalize`, so `sci-fi` finds `Sci-Fi` and `cizgi roman` finds `Çizgi Roman`. `/genres` exposes the whole catalogue (including unused names) for the admin picker, while `/items/genres` keeps returning only the names in use for the filter pills. Admin genre management reports item counts and refuses to delete used genres; a restrict FK protects the join rows against a concurrent item assignment.

## Username search
`GET /users/search` answers the site search box with public profiles, so it never carries the e-mail address. A prefix match leads, and trigram similarity keeps a mistyped name reachable; both branches run on the same normalized expression as an expression index created in the migration.

## Category delete check
Category deletion only asks whether any item references the category, not how many. The message states that items exist, because the number was never shown to the user and counting every row was work for nothing.

## IGDB game covers
Game image search uses IGDB and claims only the `Games` category. Like TMDB, the mapping is the stored category name compared case-insensitively; there is no second category list in the frontend.

Authentication follows the Twitch client-credentials flow against `https://id.twitch.tv/oauth2/token`. The credentials are sent in an `application/x-www-form-urlencoded` body first; if Twitch rejects that form with 400/401, the provider retries once with the documented query-string form. The token is cached in memory, refreshed when it is within 60 seconds of the `expires_in` deadline, and concurrent callers share one refresh through a semaphore. A 401 from IGDB invalidates the token and retries once; a second failure is the fixed provider message.

IGDB publishes four requests per second and eight open requests. A process-wide gate allows three starts in any one-second window and four requests in flight, shared by all users, so the process stays under both published limits. A 429 or any other provider failure becomes a 503 with the fixed unavailable sentence.

Search results drop games without a cover and records with `version_parent`, match the title on word boundaries (so `Hades` does not match `Hadestown`), sort by `total_rating_count` descending with missing counts last, deduplicate by cover id, and keep at most nine candidates. The catalogued `category`/`game_type` field is not filtered: the provider does not rely on a field whose meaning has changed in IGDB. Remakes are separate IGDB records and are intentionally not merged. Each game record has one cover.

Candidates use `t_cover_big_2x` for the grid and the saved image address, so the stored URL stays sharp when the poster is shown larger than the 264x374 `cover_big` box.

IGDB is free for non-commercial use under the Twitch Developer Service Agreement. Commercial use requires an IGDB partnership; see IGDB's terms before deploying commercially.

Known limitations:
- The token cache, refresh semaphore and rate gate are per process. Multiple API instances each allow three requests per second, so a deployment with several instances needs a shared limit.
- A token is lost on restart and fetched again on the next game search.

## Hardcover book covers
Book image search uses Hardcover and claims only the `Books` category. Like TMDB and IGDB, the mapping is the stored category name compared case-insensitively; the frontend reads the supported-category list from the API instead of keeping a second copy.

Hardcover exposes one GraphQL endpoint (`https://api.hardcover.app/v1/graphql`). Its published text operators (`_like`, `_ilike`, `_regex`) are not available, so the provider uses the catalogue's `search(query, query_type: "Book", per_page, page)` field. A search answer carries book documents with the title, release year, rating counts and a full cover URL. A result without a cover is dropped, the title must contain the whole normalized query as a word sequence (`animal farm` does not match `animal farming`), and the most rated then most read book is selected; equal popularity keeps Hardcover's own order.

The selected book's editions are read with one bounded query (cover-only editions, limit 40, depth three). Edition covers are ordered English first, then newest year first with missing years last, deduplicated by image URL and capped at nine. A candidate uses the edition title (falling back to the book title), the edition year (falling back to null), the edition image URL, `Hardcover` as the source and the edition id as the external id. When the selected book has fewer than three cover editions, the remaining slots are filled from the other title matches at book level; those use the book id as the external id.

Hardcover publishes sixty requests per minute and a query depth of three. A process-wide gate allows fifty starts in any sixty-second window and four requests in flight, shared by all users. A 429 or any other provider failure becomes a 503 with the fixed unavailable sentence. A 401 (invalid or expired token) or 403 (missing permission) is not retried; it becomes a fixed configuration-error sentence. A missing token answers the fixed "not configured" sentence. The token, the request body, the search term, the URL and the upstream response body never reach a log.

The token must be created with only the `read:catalog` permission. The provider searches the catalogue and reads editions; it never asks for a user library, profile or any other user-scoped field. The token lifetime is chosen by the user in the Hardcover account settings and is not hard-coded or documented as a fixed duration. A 401/403 therefore means the token has to be renewed or its permission corrected.

Hardcover's API Rules allow a personal project to link images directly from Hardcover's asset hosts. A professional project must download the images and serve them from its own server. The application keeps its existing behaviour: the picker shows the provider's public URL and the item form stores that URL; no image is copied or stored. This matches the TMDB, AniList and IGDB providers. A commercial deployment must add the download-and-serve step before using the covers.

### Open Library (removed)

The Open Library provider was removed on 2026-11-24. Its covers were work-level: one cover per work, effectively random, so the desired edition covers were not returned. Hardcover provides edition-level images instead. `Books` therefore resolves to Hardcover only, and the removal does not affect Movies, Series, Anime or Games. On 2026-11-24 all existing records were updated to Hardcover image URLs, so no record depends on Open Library any more.

Known limitations:
- The Hardcover limiter is per process; multiple API instances each allow fifty requests per minute.
- The editions query reads a bounded page (40 cover editions), so a work with more editions only offers the first page after ordering.

## Known boundaries
- Login and refresh have no brute-force rate limit.
- Review text remains after account tombstoning and may contain personally identifying information in free text.
- Admin accounts cannot be disabled (`DisabledAt` is not implemented); administrators can only delete accounts.
- Queued emails may be lost when the process shuts down or the bounded queue fills.
- Old `password_resets` rows are not cleaned up.
- `ForwardedHeaders` is off by default. Behind a trusted proxy, enable it, list the proxy in `KnownProxies` or `KnownIPNetworks`, and set `TRUSTED_CLIENT_IP_HEADER` in the frontend; otherwise visitors share the Next server's partition.

## Frontend dependency audit
`npm audit` stays clean without overrides: `eslint-config-next` accepts `typescript-eslint ^8.56.0`, and 8.73.0 brings `minimatch@11`. `eslint-plugin-react@7.37.5` still declares a peer range that ends at ESLint 9.7, so `npm install` prints a peer warning under ESLint 10; the lint suite passes, and the plugin pin can be revisited when `eslint-config-next` updates it.
