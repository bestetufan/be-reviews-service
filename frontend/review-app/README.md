# review-app

The Next.js frontend for the review service. It renders items, reviews and the
watchlist on top of the .NET API in `backend/ReviewService.API`.

## Pages

| Route | What it does |
| --- | --- |
| `/` | Browse items with search, category filter and paging |
| `/items/[id]` | Item detail, its reviews, and the form for your own review |
| `/items/new` | Redirects administrators to `/admin/items` |
| `/reviews` | Your reviews, with inline edit and delete (signed in) |
| `/watchlist` | Items you saved for later (signed in) |
| `/admin` | Three-card admin dashboard |
| `/admin/items`, `/admin/categories` | Single forms to create, update and delete catalogue entries |
| `/admin/users` | Change account roles (admin) |
| `/login`, `/register` | Credentials sign-in and registration |

Browsing is public. `middleware.ts` only guards `/reviews`, `/watchlist` and
`/admin/:path*`; admin pages also verify the administrator role on the server
and the API enforces that role on every catalogue write. `/items/new` survives
only as a redirect to `/admin/items`, so old bookmarks keep working.

## How data flows

- `lib/backend.ts` is the only place that talks to the API. It reads the
  NextAuth session on the server, attaches the access token, and returns view
  models. Server components call it directly.
- `app/actions.ts` holds the server actions (`createReviewAction`,
  `updateReviewAction`, `deleteReviewAction`, `toggleWatchlistAction`,
  `manageItemAction`, `manageCategoryAction`, `updateUserRoleAction`) plus the
  login/register/refresh helpers used by NextAuth. Forms post to these actions,
  so no token ever reaches the browser.
- `lib/auth.ts` holds `authOptions`; the route file only exports the handlers,
  because Next.js rejects extra exports from a route module.

## Configuration

Create `.env.local` (ignored by git):

```dotenv
API_BASEURI=https://localhost:7291
NEXTAUTH_URL=http://localhost:3000
NEXTAUTH_SECRET=<a long random value>
```

`API_BASEURI` must match the API profile: `https://localhost:7291` for the
`https` profile, `http://localhost:5126` for `http`.

With Node.js 22 or later and the `https` profile, trust the ASP.NET Core
development certificate and start Next.js with the system certificate store
enabled in PowerShell:

```powershell
$env:NODE_OPTIONS = "--use-system-ca"
npm run dev
```

## Commands

```powershell
npm install
npm run dev      # http://localhost:3000
npm run lint     # ESLint (next/core-web-vitals + next/typescript)
npx tsc --noEmit # type check
npm run build    # production build
```

`docs/Local-Setup.md` covers the full stack, including the Windows
`lightningcss` / `VCRUNTIME140.DLL` requirement.
