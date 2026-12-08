# MiniERP

AX 2012-inspired enterprise resource planning portfolio project built with C#, ASP.NET Core MVC, SQL Server, and Entity Framework Core.

## Status

Milestones M0-M9 are implemented. The solution is a working, multi-company, permission-gated modular monolith covering system administration, master data, procurement, inventory, sales, finance, HR/workflow, and reporting. See `docs/planningdocs/MILESTONES.md` for the milestone breakdown and `docs/planningdocs/detailedprogress.md` for line-level implementation notes.

## Feature highlights

- **Foundation/system**: ASP.NET Core Identity sign-in, role/permission claims (`Permission:<value>`), server-side active-company context validated against user assignments, audit log, number sequences, currencies, application settings.
- **Master data**: products, product categories, units of measure, customers, vendors, warehouses, locations.
- **Procurement**: purchase orders (draft -> submitted -> approved -> confirmed), product receipts, vendor invoices with over-invoice guards, three-way matching to receipts.
- **Inventory**: on-hand, inventory transactions, adjustments, transfers, reservations.
- **Sales**: sales orders (reserve -> ship -> invoice), customer invoices, payments, cancel/release behavior.
- **Finance**: chart of accounts, general journals with balanced validation, posting to immutable ledger entries, trial balance, ledger inquiry, AP/AR open-document views.
- **HR/workflow**: departments, positions, employees; workflow definitions with a single approval step; workflow assignments with approve/reject and decision metadata; purchase-order submit-to-workflow.
- **Reporting**: dashboard KPIs (inventory value, open AP/AR, ledger totals, open documents, pending workflows), inventory valuation with CSV export, sales summary, purchasing summary, finance summary.
- **Quality**: unit tests, WebApplicationFactory integration tests (full document flows and company isolation), architecture tests enforcing dependency direction, security headers, `/health` endpoint, Dockerfile, docker-compose, GitHub Actions CI.

## Tech stack

- .NET 10 (target framework) / .NET SDK 11 (pinned via `global.json`)
- ASP.NET Core MVC (Razor Views)
- Entity Framework Core + SQL Server (migrations). Tests use EF InMemory.
- ASP.NET Core Identity
- xUnit + WebApplicationFactory

## Solution structure

```text
src/
  MiniERP.Web/            MVC UI, controllers, views, view models
  MiniERP.Application/    Use cases, interfaces, validation, orchestration
  MiniERP.Domain/         Entities, domain rules, enums, value objects
  MiniERP.Infrastructure/ EF Core, persistence, Identity, integrations
  MiniERP.Contracts/      Shared API/contracts
tests/
  MiniERP.UnitTests/
  MiniERP.IntegrationTests/
  MiniERP.ArchitectureTests/
docs/
  planningdocs/           MASTER_PLAN, MILESTONES, detailed progress
  architecture/ database/ workflows/ ax-mapping/
```

### Architecture rules

- `MiniERP.Domain` has no dependencies on other MiniERP projects.
- `MiniERP.Application` depends on `Domain`.
- `MiniERP.Infrastructure` depends on `Application` and `Domain`.
- `MiniERP.Web` depends on `Application`, `Infrastructure`, and `Contracts`.
- Dependency direction is enforced by architecture tests.

## Getting started

### Prerequisites

- .NET SDK 11 (or a compatible SDK satisfying `global.json`)
- SQL Server / LocalDB for the development database

### Build and test

```powershell
dotnet build MiniERP.slnx
dotnet test MiniERP.slnx
```

### Run locally

```powershell
dotnet run --project src/MiniERP.Web
```

In Development the app applies EF migrations and seeds demo data automatically.

### Demo credentials

- URL: `https://localhost:7xxx` (see console output)
- Company: `USMF`
- User: `admin@minierp.local`
- Password: `Admin123!`

## Run with Docker

```powershell
docker compose up --build
```

- Web UI: <http://localhost:8080>
- SQL Server: `localhost,14333` (SA password from `SQL_SA_PASSWORD`, default `YourStrong!Passw0rd`)
- The compose stack sets `Database__AutoMigrate=true` so the schema and demo data are created on first start.

Override the SA password:

```powershell
$env:SQL_SA_PASSWORD = "MyStrong!Passw0rd"
docker compose up --build
```

## Configuration

Key settings (appsettings / environment variables):

- `ConnectionStrings:DefaultConnection` – SQL Server connection string.
- `Database:AutoMigrate` – apply migrations + seed on startup (defaults to true only in Development).
- `Security:EnableHttpsRedirection` – set to `false` for plain-HTTP container hosting.

Authentication and authorization are server-side: the active company is stored in the session and validated against the signed-in user's `UserCompanies` assignments. Controllers are protected by permission policies named `Permission:<permission>`; the `Administrator` role implicitly holds every permission.

## Quality and CI

- Test suites: unit (domain rules), integration (HTTP flows + company isolation), architecture (layer dependencies).
- `Dockerfile` and `docker-compose.yml` provide a SQL Server-backed deployment.
- `.github/workflows/ci.yml` restores, builds, tests, and builds the container image on push/PR to `main`.

## Documentation

- `docs/planningdocs/MASTER_PLAN.md` – scope and architecture decisions.
- `docs/planningdocs/MILESTONES.md` – delivered milestones M0-M9 and deferred items.
- `docs/planningdocs/detailedprogress.md` – detailed, commit-linked implementation log.
- `docs/planningdocs/detailedprogress` – synced copy.

## Known deferrals

Reported in the milestone docs and intentionally out of scope for this portfolio cut: financial dimensions/posting profiles, period close controls, multi-currency revaluation, automatic source-document GL posting, multi-step/conditional workflows, PDF exports, and scheduled report delivery.
