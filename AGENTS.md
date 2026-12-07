# AGENTS.md

## Project
ReviewService is a .NET 10 / EF Core 10 backend with a Next.js 16.4.6 frontend.

## Layout
- `backend/`: API, Application, Domain, Infrastructure, and test projects.
- `docs/`: architecture, decisions, setup, and testing.
- `frontend/review-app/`: Next.js application.
- `docs/`: architecture, decisions, setup, testing, and Git workflow.

## Commands
```powershell
dotnet build backend\ReviewService.sln
dotnet test backend\ReviewService.sln
Set-Location frontend\review-app
npm run lint
npx tsc --noEmit
npm run build
Set-Location ..\..
Set-Location backend
dotnet tool restore
dotnet ef migrations add NewMigration --project ReviewService.Infrastructure --startup-project ReviewService.API
```

## Rules
- Never log passwords, tokens, hashes, or secrets.
- Never commit secrets; use user-secrets locally and environment variables for containers and deployments.
- Do not run any database command or migration without explicit authorization.
- Never edit an existing migration; create a new migration.
- Follow existing code style and `.editorconfig`.
- Run relevant tests after code changes.
- Account deletion uses a tombstone; the user row is retained.
- When adding a top-level frontend route, update `UsernamePolicy.Forbidden`.

## Details
See `docs/Architecture.md`, `docs/Decisions.md`, `docs/Local-Setup.md`, and `docs/Testing.md`.
