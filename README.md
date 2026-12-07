# net-be-reviews-service

An application for managing categorized reviews and watchlists. Create categories (movies, series, books, games, POIs), add items to them, review items with a title, a 1–5 star rating and a short write-up, and keep a watchlist of things to review later.

## Architecture

```mermaid
flowchart LR
    subgraph Client["Browser"]
        UI["Next.js UI<br/>React 19 / Tailwind 4"]
    end

    subgraph Frontend["frontend/review-app :3000"]
        MW["proxy.ts<br/>route protection"]
        SA["Server Actions<br/>register / login<br/>listItems / listCategories"]
        NA["NextAuth<br/>/api/auth/[...nextauth]<br/>Credentials + JWT session"]
    end

    subgraph Backend["backend :5126"]
        CTRL["Controllers<br/>Category / Item / Review<br/>User / Watchlist"]
        UC["Application use cases<br/>one handler per use case"]
        SEC["JWT Bearer auth<br/>Password hashing"]
        EX["GlobalExceptionHandler<br/>ProblemDetails"]
        REPO["Repositories<br/>repository pattern"]
    end

    subgraph Infrastructure["ReviewService.Infrastructure"]
        EF["EF Core 10 + Npgsql<br/>DbContext / migrations"]
    end

    DB[("PostgreSQL 16.8<br/>Docker")]
    PGA["pgAdmin 4<br/>:5050"]

    UI --> MW --> SA
    UI --> NA
    NA -->|POST /users/login| CTRL
    SA -->|Authorization: Bearer| CTRL
    CTRL --> UC
    CTRL --> SEC
    CTRL --> EX
    UC --> REPO --> EF --> DB
    PGA --- DB
```

The backend is split into `ReviewService.Domain` (entities and domain exceptions), `ReviewService.Application` (models, use-case handlers, and repository/service ports), `ReviewService.Infrastructure` (EF Core context, migrations, repository implementations, and auth services), and `ReviewService.API` (controllers and HTTP concerns). Dependencies point inward: `API → Application → Domain` and `Infrastructure → Application + Domain`. The frontend talks to the API only from server-side code, with the access token taken from the NextAuth session.

## Tech stack

- **Backend:** ASP.NET Core 10, EF Core 10 (Npgsql), PostgreSQL 16, JWT Bearer, Swagger
- **Frontend:** Next.js 16 (App Router), React 19, Tailwind CSS 4, NextAuth 4
- **Tests:** xUnit, Moq, FluentAssertions, test-data builders, WebApplicationFactory (24 architecture + 347 unit + 150 integration = 521 tests; counts change as tests are added)
- **Infra:** Docker Compose (PostgreSQL + pgAdmin)

## Running locally

Prerequisites: .NET SDK (see `global.json`), Node.js, Docker.

```bash
# 1. Database
cd backend/docker
cp .env.example .env          # then edit .env and set POSTGRES_PASSWORD and PGADMIN_PASSWORD
docker compose up -d

# 2. API configuration (never commit real values)
cd ..
cp ReviewService.API/appsettings.Development.example.json ReviewService.API/appsettings.Development.json
dotnet user-secrets set "Jwt:Key" "<random value, at least 32 bytes>" --project ReviewService.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=<your POSTGRES_PASSWORD>" --project ReviewService.API

# 3. Migrations and API
dotnet ef database update --project ReviewService.Infrastructure --startup-project ReviewService.API
dotnet run --project ReviewService.API        # http://localhost:5126/swagger

# 4. Frontend (in another terminal)
cd ../frontend/review-app
# create .env.local with API_BASEURI and NEXTAUTH_SECRET (see below)
npm install
npm run dev                                    # http://localhost:3000
```

Generate random secrets with `openssl rand -base64 64` (JWT key) and `openssl rand -base64 32` (`NEXTAUTH_SECRET`).

Environment variables expected by the frontend: `API_BASEURI` (for example `http://localhost:5126`) and `NEXTAUTH_SECRET`. Passwords are hashed with bcrypt, which carries its own salt, so the backend needs no extra password environment variable.

### Demo data

When `SeedData:Enabled` is `true` and the environment is `Development`, the API creates a demo account and sample items. Never enable seeding on a public or shared instance.
