# Detailed Progress Log

This file records what was implemented, why it was implemented, and a line-by-line explanation of the code added during Milestone 1 completion and Milestone 2.

Scope note:
- Generated EF migration designer/snapshot files are explained by section because they are tool-generated and extremely large.
- Hand-written source files are explained line by line.

---

## Commit `5a687c6` — `chore: add dotnet-ef local tool manifest`

### `dotnet-tools.json`
- `{` — Starts the JSON manifest file.
- `  "version": 1,` — Uses manifest schema version 1 (the .NET local tool manifest format).
- `  "isRoot": true,` — Marks this manifest as the root manifest for the repository.
- `  "tools": {` — Begins the tools map.
- `    "dotnet-ef": {` — Registers the Entity Framework Core CLI tool.
- `      "version": "10.0.0",` — Pins the tool version so migrations are generated consistently across machines.
- `      "commands": [` — Declares command names exposed by the tool.
- `        "dotnet-ef"` — Allows running `dotnet tool run dotnet-ef ...`.
- `      ],` — Ends commands list.
- `      "rollForward": false` — Prevents automatic roll-forward; exact version keeps migrations reproducible.
- `    }` — Ends dotnet-ef tool entry.
- `  }` — Ends tools map.
- `}` — Ends JSON file.

Reason: M1 required EF Core migrations. A local tool manifest makes migration commands repeatable and avoids depending on a globally installed EF version.

---

## Commit `168fc77` — `feat(system): add initial EF Core migration and migrate-on-startup bootstrap`

### `src/MiniERP.Infrastructure/Persistence/MiniErpDbContextFactory.cs`
- `using Microsoft.EntityFrameworkCore;` — Imports EF Core APIs for DbContext options.
- `using Microsoft.EntityFrameworkCore.Design;` — Imports `IDesignTimeDbContextFactory<T>` used by `dotnet ef` at design time.
- `using MiniERP.Infrastructure.Persistence;` (namespace context) — Keeps factory in the persistence namespace near the DbContext.
- `namespace MiniERP.Infrastructure.Persistence;` — Declares the file namespace.
- `public sealed class MiniErpDbContextFactory : IDesignTimeDbContextFactory<MiniErpDbContext>` — Defines a sealed factory EF tooling can discover; sealed because it is not meant for inheritance.
- `{` — Opens class.
- `    public MiniErpDbContext CreateDbContext(string[] args)` — Required factory method; EF CLI calls this to create the context without running the web host.
- `    {` — Opens method.
- `        var optionsBuilder = new DbContextOptionsBuilder<MiniErpDbContext>();` — Creates a builder for context options.
- `        var connectionString = Environment.GetEnvironmentVariable("MINIERP_CONNECTIONSTRING")` — Reads connection string from environment variable first, allowing CI/dev overrides.
- `            ?? "Server=(localdb)\\MSSQLLocalDB;Database=MiniERP;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";` — Falls back to local SQL Server LocalDB default for developer convenience.
- `        optionsBuilder.UseSqlServer(connectionString, sql =>` — Configures SQL Server provider.
- `            sql.MigrationsAssembly(typeof(MiniErpDbContext).Assembly.FullName));` — Ensures migrations are stored in the Infrastructure assembly where the DbContext lives.
- `        return new MiniErpDbContext(optionsBuilder.Options);` — Constructs the DbContext with configured options.
- `    }` — Ends method.
- `}` — Ends class.

Reason: `dotnet ef migrations add` needs a reliable way to construct the DbContext. The factory avoids design-time failures and keeps migration generation independent of web startup side effects.

### `src/MiniERP.Web/Infrastructure/WebAppBootstrap.cs`
- `using Microsoft.EntityFrameworkCore;` — Provides `MigrateAsync()`.
- `using MiniERP.Infrastructure.Persistence;` — Gives access to `MiniErpDbContext`.
- `using MiniERP.Web.Infrastructure;` — Accesses seeder namespace members (same namespace, explicit for clarity).
- `namespace MiniERP.Web;` — Places bootstrap in web root namespace for simple Program.cs usage.
- `public static class WebAppBootstrap` — Static helper; no state needed.
- `{` — Opens class.
- `    public static async Task InitializeDatabaseAsync(WebApplication app)` — Async initialization entry point called from Program.cs.
- `    {` — Opens method.
- `        using var scope = app.Services.CreateScope();` — Creates a DI scope because DbContext/seeder services are scoped.
- `        var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();` — Resolves DbContext from scoped provider.
- `        if (app.Environment.EnvironmentName == "Testing")` — Detects integration-test environment.
- `        {` — Opens testing branch.
- `            await db.Database.EnsureCreatedAsync();` — Uses in-memory compatible schema creation for tests (migrations are SQL Server specific; tests use EF InMemory).
- `            return;` — Stops bootstrap; tests seed explicitly.
- `        }` — Ends testing branch.
- `        if (!app.Environment.IsDevelopment())` — Guards automatic migration/seeding outside development.
- `            return;` — Avoids surprising schema changes in production.
- `        await db.Database.MigrateAsync();` — Applies pending migrations in development so the DB schema matches code.
- `        await MiniErpWebSeeder.SeedAsync(scope.ServiceProvider);` — Seeds baseline system data after schema is current.
- `    }` — Ends method.
- `}` — Ends class.

Reason: M1 required replacing `EnsureCreated` with migrations. The testing exception is deliberate because the test harness uses EF InMemory and should remain isolated.

### `src/MiniERP.Infrastructure/Persistence/Migrations/20261207135244_InitialSystem.cs` (generated, explained by section)
- File header / `#nullable disable` — Standard EF migration output.
- `Up(MigrationBuilder migrationBuilder)` — Contains schema-creation operations.
- `migrationBuilder.EnsureSchema(name: "System")` — Creates the System schema for foundation tables.
- `CreateTable("Companies"...)` — Creates company/legal-entity table with audit columns and rowversion.
- `CreateTable("AuditLogs"...)` — Creates audit trail table.
- `CreateTable("Roles"/"Users"/Identity tables...)` — Creates ASP.NET Identity tables mapped to System schema.
- `CreateTable("NumberSequences"...)` — Creates per-company numbering table.
- `CreateTable("UserCompanies"...)` — Creates user-to-company assignment table.
- Index creation statements — Enforce uniqueness (`DataAreaId`, company+sequence, user+company) and query support.
- Foreign key statements — Enforce referential integrity for identity and company ownership.
- `Down(...)` — Drops created tables/schemas in reverse dependency order.

Reason: This is the first real schema baseline for Milestone 1.

