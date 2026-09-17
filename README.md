# FPTU Xperience Admin API

Secure backend foundation for the FPTU Xperience System Admin and Student Affairs (CTSV) portals. It is an independently deployable .NET 8 service; ClubHub remains a separate bounded service.

## Stack and architecture

- ASP.NET Core 8 Minimal APIs
- Entity Framework Core 8 with SQL Server 2022
- JWT Bearer / OIDC-compatible authentication
- Policy-based role authorization
- Swagger/OpenAPI, health checks, structured JSON logs, and correlation IDs

The solution is separated into `Api`, `Application`, `Domain`, and `Infrastructure`. Business endpoints belong in the API/Application layers, while provider, database, authentication, and audit implementations stay in Infrastructure.

## Prerequisites

- .NET SDK 8 (the repository `global.json` selects the latest compatible 8.0 feature band)
- SQL Server 2022, LocalDB on Windows, or Docker Desktop
- Optional: `dotnet-ef` 8.0.x for migration commands

## Run locally with .NET

Development configuration uses Windows LocalDB and a development-only JWT validation key. Override configuration with environment variables or .NET user-secrets when required.

```powershell
dotnet restore FptuXperience.Admin.sln
dotnet build FptuXperience.Admin.sln --configuration Release --no-restore
dotnet run --project src/FptuXperience.Admin.Api
```

The default Development profile serves HTTP on `http://localhost:5200`.

## Run locally with Docker Compose

Copy `.env.example` to `.env`, replace every placeholder, and configure either a trusted OIDC authority or a symmetric signing key of at least 32 characters.

```powershell
Copy-Item .env.example .env
docker compose up --build
```

The default Compose URL is `http://localhost:7200`. SQL data is retained in the named `admin-sql-data` volume. Migrations are applied by the API during startup after SQL Server becomes healthy.

## Configuration

ASP.NET Core environment variable mapping uses double underscores. Production must provide:

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings__DefaultConnection` | SQL Server connection string |
| `Jwt__Issuer` | Exact trusted token issuer |
| `Jwt__Audience` | Exact Admin API audience |
| `Jwt__Authority` | OIDC discovery/JWKS authority (preferred), or configure `Jwt__SigningKey` |
| `Jwt__MetadataAddress` | Optional explicit OIDC metadata URL |
| `Jwt__RequireHttpsMetadata` | Keep `true` outside local development |
| `Cors__AllowedOrigins__0` | Exact Admin frontend origin; wildcards are not accepted |
| `OpenApi__Enabled` | Whether Swagger is exposed outside Development/Test |
| `Database__ApplyMigrationsAtStartup` | Apply checked-in EF migrations at startup |

Do not put production connection strings, JWT keys, tokens, or provider secrets in committed settings files. Store them in the deployment platform's secret manager.

## Authentication and roles

The API validates bearer tokens; it does not issue tokens. The final identity provider can be Google-backed or any standards-compatible OIDC provider because provider concerns remain in Infrastructure. Tokens must contain a stable subject, the configured issuer/audience, valid lifetime/signature, and one or more roles.

Supported roles are centralized:

- `ADMIN` can access `/api/v1/admin/**`.
- `STUDENT_AFFAIRS_ADMIN` can access `/api/v1/student-affairs/**`.
- Both can access endpoints protected by the `BackofficeUser` policy, including `GET /api/v1/me`.

Roles are accepted from standard role claims and normalized server-side. A request body, query string, or arbitrary header cannot select an actor or elevate a role. `GET /api/v1/me` exposes only normalized subject, email, and roles—never the raw token.

## API conventions

- New administrative endpoints use the `/api/v1/...` route prefix.
- Protected requests use `Authorization: Bearer <access-token>`.
- Clients may send a safe `X-Correlation-ID` (up to 128 characters); the API otherwise generates one. The same value is returned in the response, logs, errors, and audit entries.
- Errors use one envelope containing `code`, `message`, optional validation `details`, and `correlationId`.
- List endpoints use one-based `page` and `pageSize`; defaults are 1 and 20 and the maximum page size is 100.
- `401` means missing/invalid authentication; `403` means an authenticated actor lacks the policy role.

Foundation endpoints:

| Method and path | Policy | Purpose |
| --- | --- | --- |
| `GET /api/v1/me` | Backoffice user | Safe normalized current actor |
| `GET /api/v1/admin/me` | ADMIN | System Admin boundary proof |
| `GET /api/v1/student-affairs/me` | STUDENT_AFFAIRS_ADMIN | CTSV boundary proof |
| `GET /api/v1/admin/audit-events` | ADMIN | Paginated audit records |
| `GET /api/v1/admin/audit-events/{id}` | ADMIN | Audit record lookup |

## Swagger and health

- Swagger UI: `http://localhost:5200/swagger`
- OpenAPI JSON: `http://localhost:5200/swagger/v1/swagger.json`
- Liveness: `GET /health/live` (process is alive; no dependency check)
- Readiness: `GET /health/ready` (includes database connectivity)

Swagger is enabled automatically in Development and Test. Production exposure is opt-in through `OpenApi__Enabled=true`.

## Database migrations

The initial migration creates only the `AuditRecords` table and its query indexes. External identity remains authoritative, so this foundation does not create local user or credential tables. Audit creation is an internal application concern; there is deliberately no production endpoint that lets a client manufacture an audit event. The integration test host exposes a test-only audited operation to verify actor derivation and validation.

```powershell
dotnet tool install --global dotnet-ef --version 8.0.18
dotnet ef database update --project src/FptuXperience.Admin.Infrastructure --startup-project src/FptuXperience.Admin.Api
dotnet ef migrations has-pending-model-changes --project src/FptuXperience.Admin.Infrastructure --startup-project src/FptuXperience.Admin.Api
```

## Build and tests

```powershell
dotnet restore FptuXperience.Admin.sln
dotnet format FptuXperience.Admin.sln --no-restore --verify-no-changes
dotnet build FptuXperience.Admin.sln --configuration Release --no-restore -warnaserror
dotnet test FptuXperience.Admin.sln --configuration Release --no-build
```

Most integration tests use an isolated in-memory SQLite database. The clean-database migration test runs against SQL Server when `ADMIN_API_TEST_CONNECTION_STRING` is set; CI requires it and provisions SQL Server 2022. The test creates and deletes a uniquely named database and never targets production.

## CI and deployment

`.github/workflows/backend-ci.yml` restores, verifies formatting, builds with warnings as errors, checks the EF migration model, runs all tests against a SQL Server service container, verifies OpenAPI through integration tests, and builds the production image. Docker runs the application as the base image's unprivileged user. Production configuration and secrets are injected at runtime.
