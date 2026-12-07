# Local Setup

## Requirements
.NET 10 SDK (10.0.403+, pinned by `global.json`); Docker Desktop; Node 20 LTS; Microsoft Visual C++ 2015–2022 Redistributable (Windows).
Run `dotnet tool restore` once from `backend` so the pinned Entity Framework tool is available. With an older SDK, C# Dev Kit reports a "global.json needs an update" error.

## Setup
1. From the repository root, create the frontend environment file and start the development stack:
```powershell
Set-Location frontend\review-app
$secret = node -e "console.log(require('crypto').randomBytes(32).toString('base64url'))"
@"
API_BASEURI=http://localhost:5126
NEXTAUTH_URL=http://localhost:3000
NEXTAUTH_SECRET=$secret
"@ | Set-Content -Encoding utf8 .env.local
Set-Location ..\..\backend\docker
docker compose up -d
```
Compose starts PostgreSQL, pgAdmin, Mailpit, the API, and the frontend. On an empty development database, API startup applies migrations and seeds the demo data.

| Service | Address |
| --- | --- |
| API | `http://localhost:5126` |
| Frontend | `http://localhost:3000` |
| PostgreSQL | `localhost:5432` |
| pgAdmin | `http://localhost:5050` |
| Mailpit SMTP / inbox | `localhost:1025` / `http://localhost:8025` |

2. For an existing database, update its schema only when authorized:
```powershell
Set-Location backend
dotnet tool restore
dotnet ef database update --project ReviewService.Infrastructure --startup-project ReviewService.API
```
3. To run the API and frontend on the host instead of their Compose services:
```powershell
Set-Location backend\docker
docker compose stop api app
```
In separate terminals:
```powershell
Set-Location backend
dotnet watch run --project ReviewService.API --launch-profile http
```
```powershell
Set-Location frontend\review-app
npm ci
npm run dev
```
4. Restart the frontend service after changing frontend code. The bind mount does not forward file events on Windows and macOS, so the Next.js dev server can keep serving the previous bundle even though the source changed. The API is not affected because it runs `dotnet watch` with polling enabled.
```powershell
docker restart review-app
```
5. Development seed account: `demo@example.com` / `demodemo`.

When changing `backend/docker/.env`, recreate the affected Compose service so it
loads the new values; `docker restart` alone does not reread `.env`. Environment
variables already set in the shell, including `SMTP_*`, take precedence over
values in `.env`.

## Game image search (IGDB)
IGDB uses a Twitch application token. Registering an application is only needed for the Games poster search; the rest of the stack runs without it.

1. Sign in at Twitch and enable two-factor authentication on the account.
2. In the [Twitch Developer Console](https://dev.twitch.tv/console/apps), register an application. Choose **Confidential** as the client type. The OAuth Redirect URL is not used by IGDB; `http://localhost` is enough.
3. Open the application and generate a **Client Secret**.
4. Put the pair in `backend/docker/.env` (never commit real values):
```dotenv
Igdb__ClientId=your-client-id
Igdb__ClientSecret=your-client-secret
```
5. Recreate the API service so Compose forwards the new environment variables:
```powershell
Set-Location backend\docker
docker compose up -d --force-recreate api
```
Without the pair, `GET /admin/image-search` for a Games category answers 503 with the fixed "not configured" message; Movies, Series and Anime keep working, and Books depends on its own Hardcover token.

## Book image search (Hardcover)
Hardcover uses a personal API token with only the `read:catalog` permission. The token is only needed for the Books poster search; the rest of the stack runs without it.

1. Sign in at Hardcover and open the API settings.
2. Create an API token and grant only `read:catalog`; do not add library, profile or write permissions.
3. Choose the token lifetime in the Hardcover settings. Note the expiry date and add a renewal reminder to your calendar; an expired or wrongly scoped token makes the Books search answer the fixed configuration-error message.
4. Put the token in `backend/docker/.env` (never commit real values):
```dotenv
Hardcover__ApiToken=your-hardcover-token
```
5. Recreate the API service so Compose forwards the new environment variable:
```powershell
Set-Location backend\docker
docker compose up -d --force-recreate api
```
Without the token, `GET /admin/image-search` for a Books category answers 503 with the fixed "not configured" message; Movies, Series, Anime and Games keep working.

## Real email (optional)
Compose sends password-reset and activation mail to Mailpit by default, so no SMTP credentials are needed. To deliver real mail, put an SMTP account in `backend/docker/.env` (never commit real values) and recreate the API service:
```dotenv
SMTP_HOST=smtp.example.com
SMTP_PORT=587
SMTP_USERNAME=your-smtp-username
SMTP_PASSWORD=your-smtp-app-password
SMTP_FROM_ADDRESS=no-reply@example.com
SMTP_FROM_NAME=Review Service
SMTP_USE_SSL=false
```
Run the recreate command from `backend\docker`:
```powershell
Set-Location backend\docker
docker compose up -d --force-recreate api
```
Use an app password rather than the account password; port 587 upgrades to TLS when the server offers it. Leaving the block unset keeps the Mailpit setup above. Running the API on the host reads the same keys from user-secrets:
```powershell
Set-Location backend
dotnet user-secrets set "Smtp:Host" "smtp.example.com" --project ReviewService.API
dotnet user-secrets set "Smtp:Port" "587" --project ReviewService.API
dotnet user-secrets set "Smtp:Username" "your-smtp-username" --project ReviewService.API
dotnet user-secrets set "Smtp:Password" "your-smtp-app-password" --project ReviewService.API
dotnet user-secrets set "Smtp:FromAddress" "no-reply@example.com" --project ReviewService.API
```

## Configuration
| Key | Example | Purpose |
| --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | `Host=postgres;Port=5432;Database=postgres;Username=postgres;Password=<dev-password>` | PostgreSQL connection |
| `Database:InitializeWhenEmpty` | `true` | Bootstrap an empty development database |
| `SeedData:Enabled` | `true` | Seed an empty development database |
| `Jwt:Key` | `<development-only 64-character key>` | Sign access and refresh tokens |
| `Jwt:AccessTokenMinutes` | `60` | Access-token lifetime |
| `Admin:Usernames` | `demo,admin` | Promote these accounts at startup |
| `PasswordReset:TokenLifetimeMinutes` | `30` | Reset-token lifetime |
| `PasswordReset:EmailHourlyLimit` | `3` | Per-address reset-mail budget |
| `EmailVerification:TokenLifetimeMinutes` | `1440` | Activation-token lifetime |
| `EmailVerification:EmailHourlyLimit` | `3` | Per-address activation-mail budget |
| `RateLimiting:PermitLimit` | `5` | Requests per IP per credential endpoint |
| `RateLimiting:WindowSeconds` | `900` | IP-limit window per endpoint |
| `Tmdb:ApiKey` | `<optional key>` | TMDB image search |
| `Tmdb:ReadAccessToken` | `<optional token>` | Alternative TMDB credential; takes precedence |
| `Hardcover:ApiToken` | `your-hardcover-token` (fake) | Hardcover token with `read:catalog` for Books |
| `Hardcover:BaseUrl` | `https://api.hardcover.app/v1/graphql` | Hardcover GraphQL endpoint |
| `Igdb:ClientId` | `your-client-id` (fake) | Twitch application client id for IGDB |
| `Igdb:ClientSecret` | `your-client-secret` (fake) | Twitch application client secret for IGDB |
| `Igdb:BaseUrl` | `https://api.igdb.com/v4/` | IGDB API endpoint |
| `Igdb:TokenBaseUrl` | `https://id.twitch.tv/oauth2/` | Twitch token endpoint |
| `ProfileImages:Directory` | `/data/profile-images` | Uploaded-photo storage |
| `ProfileImages:PublicBaseUrl` | `http://localhost:5126` | Browser-visible photo URL base |
| `ProfileImages:RequestPath` | `/uploads/profile` | API photo-serving path |
| `Smtp:Host` | `mailpit` (Compose) / `localhost` (host) | SMTP server |
| `Smtp:Port` | `1025` | SMTP port |
| `Smtp:FromAddress` | `no-reply@review.local` | Sender address |
| `Smtp:FromName` | `Review Service` | Sender display name |
| `Smtp:UseSsl` | `false` | Enable SMTP TLS |
| `Smtp:Username` | `<optional deployment secret>` | SMTP authentication (empty skips it) |
| `Smtp:Password` | `<optional deployment secret>` | SMTP authentication |
| `Frontend:BaseUrl` | `http://localhost:3000` | Password-reset and activation link base |
| `API_BASEURI` | `http://localhost:5126` (host); `http://api:5126` (Compose) | Server-side frontend API URL |
| `TRUSTED_CLIENT_IP_HEADER` | unset; `x-forwarded-for` behind a trusted proxy | Client address header forwarded to the API |
| `ForwardedHeaders:Enabled` | `false`; `true` behind a trusted proxy | Read the forwarded client address |
| `ForwardedHeaders:ForwardLimit` | `1` | Trusted proxy hops in `X-Forwarded-For` |
| `ForwardedHeaders:KnownProxies` | `[]` | Trusted proxy addresses |
| `ForwardedHeaders:KnownIPNetworks` | `[]` | Trusted proxy networks |
| `NEXTAUTH_URL` | `http://localhost:3000` | Frontend public URL |
| `NEXTAUTH_SECRET` | `<random secret>` | Sign frontend sessions |

## Troubleshooting
- `column "X" does not exist`: startup applies migrations only when the database is empty. For an existing database, run step 2's `dotnet ef database update`.
- Compose service names are `api` and `app`; their container names are `review-api` and `review-app`.
- From `backend\docker`, view API and frontend logs with `docker compose logs -f api app`.

## Try password reset
1. Open `http://localhost:3000/forgot-password` and submit `demo@example.com`.
2. Open Mailpit at `http://localhost:8025`.
3. Open the reset email and follow its link.
4. Set a new password of 8–64 characters, then sign in with it.

## Try email activation
1. Open `http://localhost:3000/register` and create an account with an address you can see in Mailpit.
2. Open Mailpit at `http://localhost:8025` and follow the "Confirm my email address" link.
3. Press the confirmation button, then sign in with the new account. Signing in before confirming answers "Confirm your email address before signing in."

## Reset the development database
This deletes the local Compose volumes and their data.
```powershell
Set-Location backend\docker
docker compose down -v
docker compose up -d
```
