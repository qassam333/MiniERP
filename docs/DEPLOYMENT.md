# Deployment

MiniERP is a single ASP.NET Core MVC app backed by SQL Server. This document covers local, container, and CI usage.

## Local development

1. Configure SQL Server / LocalDB via `src/MiniERP.Web/appsettings.Development.json` (or `ConnectionStrings__DefaultConnection`).
2. Run:

```powershell
dotnet run --project src/MiniERP.Web
```

In Development the app runs EF migrations and seeds demo data (company `USMF`, admin `admin@minierp.local` / `Admin123!`, roles, number sequences, chart of accounts, master data).

## Docker Compose

```powershell
docker compose up --build
```

Services:

- `web` – published app on `http://localhost:8080` (`ASPNETCORE_URLS=http://+:8080`).
- `sqlserver` – SQL Server 2022 on `localhost,14333`, data in the `sqldata` volume.

Environment:

- `SQL_SA_PASSWORD` – SA password (default `YourStrong!Passw0rd`). Override for anything non-local.
- `ConnectionStrings__DefaultConnection` – overridden by compose to point at the `sqlserver` service.
- `Database__AutoMigrate=true` – apply migrations and seed on startup.
- `Security__EnableHttpsRedirection=false` – required when terminating TLS elsewhere or serving plain HTTP.

## Health and operations

- `GET /health` returns JSON `{ "status": "Healthy" | "Unhealthy" }` based on a database connectivity probe.
- Security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Permissions-Policy`) are added to every response.
- HSTS is enabled outside Development.

## CI

`.github/workflows/ci.yml` runs on pushes/PRs to `main`:

1. restore, build (Release), and test the solution;
2. build the container image with `docker build`.

## Production notes

- Supply secrets (SQL password, HTTPS certificates) via environment variables or your platform's secret store; do not commit them.
- Set `Database__AutoMigrate=false` if you prefer an out-of-band migration step, then run `dotnet ef database update` against the target database.
- Put the app behind a TLS-terminating reverse proxy and keep `Security__EnableHttpsRedirection=false` only when the proxy forwards plain HTTP internally.
