# Testing

How the backend test suites are built, hosted and run. The commands and project
rules live in `AGENTS.md` → Commands and Rules.

## Projects

- `ReviewService.Tests.Unit` — one folder per concern (`Api/`, `Builders/`,
  `Controllers/`, `Exceptions/`, `Fixtures/`, `Handlers/`, `Items/`, `Models/`,
  `Repositories/`, `Seed/`, `Services/`, `Users/`). The namespace
  follows the folder (`ReviewService.Tests.Unit.Controllers`, ...), so the
  project tree and the class names tell the same story.
- `UsernamePolicyReservedRouteTests` reads route directories from
  `frontend/review-app/app`; it requires a full repository checkout.
- `ReviewService.Tests.Architecture` — one class per rule (`LayeringTests`,
  `ApplicationRegistrationTests`, `AdminOnlyEndpointTests`), because these
  inspect assemblies and attributes rather than behaviour. The classes sit at the
  project root and the namespace is `ReviewService.Tests.Architecture`.
- `ReviewService.Tests.Integration` — the end-to-end layer described below.

## Integration host

`ReviewServiceApiFactory` boots the real entry point with
`WebApplicationFactory` and drives it over `HttpClient`, so routing, model
binding, authentication, authorization, the handlers, the repositories and EF
Core all execute.

- It uses Testcontainers, not the compose stack: one xUnit collection fixture
  shares a single `postgres:16.8-alpine3.21` container on a random port across
  the suite.
- Migrations create the schema, and Respawn resets data between tests while
  keeping `__EFMigrationsHistory`.
- The host starts in the `Testing` environment, which keeps
  `appsettings.Development.json` out of the test host.
- `Program` is a public partial class solely so the factory can name the entry
  point.
- Only the Docker daemon has to be up: the `review-db` container is never
  touched, and the suite does not care whether `docker compose up` is running.
- `IEmailQueue` is replaced with `RecordingEmailQueue`, so a test reads the
  queued mail synchronously and extracts the reset or activation token from the
  link; no SMTP server or Mailpit is involved.
- Registration starts unconfirmed, so a test that only needs a signed-in
  user calls `ConfirmEmailAsync` on the factory after registering; the
  activation tests themselves drive the real link.

## Environment and data

- `Jwt:*` reaches the test host as process environment variables set in the
  factory's static constructor. The API reads the key while registering
  services, which happens before the factory's configuration callbacks run, so
  moving it into configuration would fail at startup.
- `RateLimiting__PermitLimit`, `PasswordReset__EmailHourlyLimit` and
  `EmailVerification__EmailHourlyLimit` follow the same rule: the factory
  constructor sets them before the host is built. The defaults (1000 and 3) stay
  out of the way; the tests that expect a `429` or a silent hourly stop pass a
  lower value and get their own factory.
- `Frontend__BaseUrl` points at a fixed test address
  (`ReviewServiceApiFactory.FrontendBaseUrl`), which is what the reset link is
  built from and what the tests parse the token out of.
- `DbUpdateException` translation is asserted here rather than in unit tests:
  SQLite raises `SqliteException`, so the Postgres error codes never appear under
  that provider.

## Running

```powershell
dotnet test backend\ReviewService.sln -p:BaseOutputPath=$env:TEMP\reviewbuild\bin\
```

The `-p:BaseOutputPath` keeps the build out of `backend/ReviewService.API/bin`,
where a running API holds the DLLs and the copy fails with `MSB3027`.
