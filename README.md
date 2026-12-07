# MiniERP

AX 2012-inspired enterprise resource planning portfolio project built with C#, ASP.NET Core MVC, SQL Server, and Entity Framework Core.

## Status

Milestone 1 (Foundation) complete. The solution has a working authenticated, multi-company foundation: EF Core SQL Server persistence with migrations, ASP.NET Core Identity, server-side company context, audit logging, number sequences, and system administration screens (companies, users, roles/permissions, currencies, settings, audit log). Business modules will be implemented incrementally following `docs/MASTER_PLAN.md` and `docs/planningdocs/MILESTONES.md`.

## Tech stack

- .NET 10 (target framework) / .NET SDK 11 (local SDK)
- ASP.NET Core MVC (Razor Views)
- Entity Framework Core + SQL Server (migrations)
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
  MASTER_PLAN.md
  architecture/
  database/
  workflows/
  ax-mapping/
```

## Architecture rules

- `MiniERP.Domain` has no dependencies on other MiniERP projects.
- `MiniERP.Application` depends on `Domain`.
- `MiniERP.Infrastructure` depends on `Application` and `Domain`.
- `MiniERP.Web` depends on `Application`, `Infrastructure`, and `Contracts`.
- Dependency direction is enforced by architecture tests.

## Getting started

### Prerequisites

- .NET SDK 10+ (project currently targets `net10.0`)
- SQL Server (for later phases)

### Build

```powershell
dotnet build MiniERP.slnx
```

### Test

```powershell
dotnet test MiniERP.slnx
```

### Run

```powershell
dotnet run --project src/MiniERP.Web/MiniERP.Web.csproj
```

Then open the URL shown in the console (default ASP.NET Core local URL).

The database is created and migrated automatically on startup in development. The development seed creates the `USMF` company, core roles, currencies, settings, number sequences, and an administrator account:

- Email: `admin@minierp.local`
- Password: `Admin123!`

### Migrations

The repository pins `dotnet-ef` as a local tool (`dotnet-tools.json`):

```powershell
dotnet tool restore
dotnet tool run dotnet-ef migrations add <Name> --project src/MiniERP.Infrastructure --startup-project src/MiniERP.Web --output-dir Persistence/Migrations
```

## Documentation

- [Master plan](docs/MASTER_PLAN.md)
- [Delivery milestones](docs/planningdocs/MILESTONES.md)
- [AX 2012 mapping (placeholder)](docs/ax-mapping/AX-2012-MAPPING.md)

## Scope note

This project is inspired by Microsoft Dynamics AX 2012 concepts for learning and portfolio purposes. It does not implement the AX runtime, X++, MorphX/AOT, or AX database compatibility.
