# Detailed Progress Log

This file records what was implemented, why it was implemented, and a line-by-line explanation of the code added during Milestone 1 completion and Milestone 2.

Scope note:
- Generated EF migration designer/snapshot files are explained by section because they are tool-generated and extremely large.
- Hand-written source files are explained line by line.

---

## Commit `5a687c6` â€” `chore: add dotnet-ef local tool manifest`

### `dotnet-tools.json`
- `{` â€” Starts the JSON manifest file.
- `  "version": 1,` â€” Uses manifest schema version 1 (the .NET local tool manifest format).
- `  "isRoot": true,` â€” Marks this manifest as the root manifest for the repository.
- `  "tools": {` â€” Begins the tools map.
- `    "dotnet-ef": {` â€” Registers the Entity Framework Core CLI tool.
- `      "version": "10.0.0",` â€” Pins the tool version so migrations are generated consistently across machines.
- `      "commands": [` â€” Declares command names exposed by the tool.
- `        "dotnet-ef"` â€” Allows running `dotnet tool run dotnet-ef ...`.
- `      ],` â€” Ends commands list.
- `      "rollForward": false` â€” Prevents automatic roll-forward; exact version keeps migrations reproducible.
- `    }` â€” Ends dotnet-ef tool entry.
- `  }` â€” Ends tools map.
- `}` â€” Ends JSON file.

Reason: M1 required EF Core migrations. A local tool manifest makes migration commands repeatable and avoids depending on a globally installed EF version.

---

## Commit `168fc77` â€” `feat(system): add initial EF Core migration and migrate-on-startup bootstrap`

### `src/MiniERP.Infrastructure/Persistence/MiniErpDbContextFactory.cs`
- `using Microsoft.EntityFrameworkCore;` â€” Imports EF Core APIs for DbContext options.
- `using Microsoft.EntityFrameworkCore.Design;` â€” Imports `IDesignTimeDbContextFactory<T>` used by `dotnet ef` at design time.
- `using MiniERP.Infrastructure.Persistence;` (namespace context) â€” Keeps factory in the persistence namespace near the DbContext.
- `namespace MiniERP.Infrastructure.Persistence;` â€” Declares the file namespace.
- `public sealed class MiniErpDbContextFactory : IDesignTimeDbContextFactory<MiniErpDbContext>` â€” Defines a sealed factory EF tooling can discover; sealed because it is not meant for inheritance.
- `{` â€” Opens class.
- `    public MiniErpDbContext CreateDbContext(string[] args)` â€” Required factory method; EF CLI calls this to create the context without running the web host.
- `    {` â€” Opens method.
- `        var optionsBuilder = new DbContextOptionsBuilder<MiniErpDbContext>();` â€” Creates a builder for context options.
- `        var connectionString = Environment.GetEnvironmentVariable("MINIERP_CONNECTIONSTRING")` â€” Reads connection string from environment variable first, allowing CI/dev overrides.
- `            ?? "Server=(localdb)\\MSSQLLocalDB;Database=MiniERP;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";` â€” Falls back to local SQL Server LocalDB default for developer convenience.
- `        optionsBuilder.UseSqlServer(connectionString, sql =>` â€” Configures SQL Server provider.
- `            sql.MigrationsAssembly(typeof(MiniErpDbContext).Assembly.FullName));` â€” Ensures migrations are stored in the Infrastructure assembly where the DbContext lives.
- `        return new MiniErpDbContext(optionsBuilder.Options);` â€” Constructs the DbContext with configured options.
- `    }` â€” Ends method.
- `}` â€” Ends class.

Reason: `dotnet ef migrations add` needs a reliable way to construct the DbContext. The factory avoids design-time failures and keeps migration generation independent of web startup side effects.

### `src/MiniERP.Web/Infrastructure/WebAppBootstrap.cs`
- `using Microsoft.EntityFrameworkCore;` â€” Provides `MigrateAsync()`.
- `using MiniERP.Infrastructure.Persistence;` â€” Gives access to `MiniErpDbContext`.
- `using MiniERP.Web.Infrastructure;` â€” Accesses seeder namespace members (same namespace, explicit for clarity).
- `namespace MiniERP.Web;` â€” Places bootstrap in web root namespace for simple Program.cs usage.
- `public static class WebAppBootstrap` â€” Static helper; no state needed.
- `{` â€” Opens class.
- `    public static async Task InitializeDatabaseAsync(WebApplication app)` â€” Async initialization entry point called from Program.cs.
- `    {` â€” Opens method.
- `        using var scope = app.Services.CreateScope();` â€” Creates a DI scope because DbContext/seeder services are scoped.
- `        var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();` â€” Resolves DbContext from scoped provider.
- `        if (app.Environment.EnvironmentName == "Testing")` â€” Detects integration-test environment.
- `        {` â€” Opens testing branch.
- `            await db.Database.EnsureCreatedAsync();` â€” Uses in-memory compatible schema creation for tests (migrations are SQL Server specific; tests use EF InMemory).
- `            return;` â€” Stops bootstrap; tests seed explicitly.
- `        }` â€” Ends testing branch.
- `        if (!app.Environment.IsDevelopment())` â€” Guards automatic migration/seeding outside development.
- `            return;` â€” Avoids surprising schema changes in production.
- `        await db.Database.MigrateAsync();` â€” Applies pending migrations in development so the DB schema matches code.
- `        await MiniErpWebSeeder.SeedAsync(scope.ServiceProvider);` â€” Seeds baseline system data after schema is current.
- `    }` â€” Ends method.
- `}` â€” Ends class.

Reason: M1 required replacing `EnsureCreated` with migrations. The testing exception is deliberate because the test harness uses EF InMemory and should remain isolated.

### `src/MiniERP.Infrastructure/Persistence/Migrations/20261207135244_InitialSystem.cs` (generated, explained by section)
- File header / `#nullable disable` â€” Standard EF migration output.
- `Up(MigrationBuilder migrationBuilder)` â€” Contains schema-creation operations.
- `migrationBuilder.EnsureSchema(name: "System")` â€” Creates the System schema for foundation tables.
- `CreateTable("Companies"...)` â€” Creates company/legal-entity table with audit columns and rowversion.
- `CreateTable("AuditLogs"...)` â€” Creates audit trail table.
- `CreateTable("Roles"/"Users"/Identity tables...)` â€” Creates ASP.NET Identity tables mapped to System schema.
- `CreateTable("NumberSequences"...)` â€” Creates per-company numbering table.
- `CreateTable("UserCompanies"...)` â€” Creates user-to-company assignment table.
- Index creation statements â€” Enforce uniqueness (`DataAreaId`, company+sequence, user+company) and query support.
- Foreign key statements â€” Enforce referential integrity for identity and company ownership.
- `Down(...)` â€” Drops created tables/schemas in reverse dependency order.

Reason: This is the first real schema baseline for Milestone 1.


---

## Commit `8de47b0` â€” `feat(system): add audit logging save-changes interceptor`

### `src/MiniERP.Infrastructure/Auditing/AuditingSaveChangesInterceptor.cs`
- `using Microsoft.EntityFrameworkCore;` â€” Imports EF Core types like `EntityState` and `DbContext`.
- `using Microsoft.EntityFrameworkCore.Diagnostics;` â€” Imports `SaveChangesInterceptor` base class and event data types.
- `using MiniERP.Application.Common.Interfaces;` â€” Imports current user/company/date abstractions (keeps infrastructure depending on application contracts).
- `using MiniERP.Domain.Common;` â€” Imports `AuditableEntity` and `CompanyEntity` base types.
- `using MiniERP.Domain.Entities.System;` â€” Imports `AuditLog` and `Company` entities.
- `namespace MiniERP.Infrastructure.Auditing;` â€” Places interceptor in infrastructure auditing namespace.
- `public sealed class AuditingSaveChangesInterceptor : SaveChangesInterceptor` â€” Declares a sealed EF interceptor that hooks into SaveChanges.
- `{` â€” Opens class.
- `    private readonly ICurrentUserContext _user;` â€” Holds current user context for audit attribution.
- `    private readonly ICurrentCompanyContext _company;` â€” Holds company context (available for future use / consistency with DI).
- `    private readonly IDateTime _clock;` â€” Holds clock abstraction for testable timestamps.
- `    public AuditingSaveChangesInterceptor(ICurrentUserContext user, ICurrentCompanyContext company, IDateTime clock)` â€” Constructor for DI.
- `    {` â€” Opens constructor.
- `        _user = user;` â€” Stores user context.
- `        _company = company;` â€” Stores company context.
- `        _clock = clock;` â€” Stores clock service.
- `    }` â€” Ends constructor.
- `    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)` â€” Sync SaveChanges hook.
- `    {` â€” Opens method.
- `        ApplyAuditing(eventData.Context);` â€” Applies audit stamps/logs before EF writes.
- `        return base.SavingChanges(eventData, result);` â€” Continues normal EF pipeline.
- `    }` â€” Ends method.
- `    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)` â€” Async SaveChanges hook.
- `    {` â€” Opens method.
- `        ApplyAuditing(eventData.Context);` â€” Same audit logic for async saves.
- `        return base.SavingChangesAsync(eventData, result, cancellationToken);` â€” Continues normal async pipeline.
- `    }` â€” Ends method.
- `    private void ApplyAuditing(DbContext? context)` â€” Central audit logic.
- `    {` â€” Opens method.
- `        if (context is null) return;` â€” Guard: nothing to audit without a context.
- `        var utcNow = _clock.UtcNow;` â€” Captures one UTC timestamp for consistency across all entries in this save.
- `        var userId = _user.UserId;` â€” Captures current user id (nullable for system/background operations).
- `        var userName = _user.UserName;` â€” Captures current username for human-readable audit rows.
- `        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())` â€” Iterates only entities that inherit audit fields.
- `        {` â€” Opens loop.
- `            if (entry.State == EntityState.Added)` â€” Handles inserts.
- `            {` â€” Opens added branch.
- `                entry.Property(nameof(AuditableEntity.CreatedDateTime)).CurrentValue = utcNow;` â€” Sets creation timestamp.
- `                entry.Property(nameof(AuditableEntity.CreatedBy)).CurrentValue = userId;` â€” Sets creator user id.
- `                entry.Property(nameof(AuditableEntity.ModifiedDateTime)).CurrentValue = utcNow;` â€” Also sets modified timestamp on create for consistency.
- `                entry.Property(nameof(AuditableEntity.ModifiedBy)).CurrentValue = userId;` â€” Sets modifier on create.
- `            }` â€” Ends added branch.
- `            else if (entry.State == EntityState.Modified)` â€” Handles updates.
- `            {` â€” Opens modified branch.
- `                entry.Property(nameof(AuditableEntity.ModifiedDateTime)).CurrentValue = utcNow;` â€” Updates modification timestamp.
- `                entry.Property(nameof(AuditableEntity.ModifiedBy)).CurrentValue = userId;` â€” Updates modifier user id.
- `            }` â€” Ends modified branch.
- `        }` â€” Ends auditable-entity loop.
- `        // Write audit log entries for added/modified/deleted company-owned or important entities.` â€” Explains next block.
- `        var auditEntries = new List<AuditLog>();` â€” Collects audit rows to add in one batch.
- `        foreach (var entry in context.ChangeTracker.Entries())` â€” Iterates all tracked entries (not only AuditableEntity).
- `        {` â€” Opens loop.
- `            if (entry.Entity is AuditLog) continue;` â€” Prevents recursive/self-auditing of audit rows.
- `            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;` â€” Only logs actual data changes.
- `            var entityName = entry.Entity.GetType().Name;` â€” Stores entity type name for the audit record.
- `            var key = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString();` â€” Captures primary key value when available.
- `            var action = entry.State switch` â€” Maps EF state to business action label.
- `            {` â€” Opens switch.
- `                EntityState.Added => "Created",` â€” Insert => Created.
- `                EntityState.Modified => "Modified",` â€” Update => Modified.
- `                EntityState.Deleted => "Deleted",` â€” Delete => Deleted.
- `                _ => "Changed"` â€” Fallback (should not occur due to filter).
- `            };` â€” Ends switch.
- `            long? companyId = null;` â€” Defaults company id to null for global entities.
- `            string? dataAreaId = null;` â€” Defaults DataAreaId to null.
- `            if (entry.Entity is CompanyEntity ce)` â€” If entity is company-scoped, capture its scope.
- `            {` â€” Opens company-entity branch.
- `                companyId = ce.CompanyId;` â€” Records owning company id.
- `                dataAreaId = ce.DataAreaId;` â€” Records owning company code.
- `            }` â€” Ends branch.
- `            else if (entry.Entity is Company c)` â€” Special case: Company itself carries DataAreaId but is not a CompanyEntity.
- `            {` â€” Opens branch.
- `                companyId = c.RecId == 0 ? null : c.RecId;` â€” Uses RecId when persisted; null for new company before key assigned.
- `                dataAreaId = c.DataAreaId;` â€” Records company code.
- `            }` â€” Ends branch.
- `            auditEntries.Add(new AuditLog(utcNow, userId, userName, companyId, dataAreaId, action, entityName, key, null));` â€” Creates immutable audit row (details null for now; can be extended later).
- `        }` â€” Ends loop.
- `        if (auditEntries.Count > 0)` â€” Avoids unnecessary DbSet access when no changes.
- `            context.Set<AuditLog>().AddRange(auditEntries);` â€” Adds audit rows to the same transaction/save.
- `    }` â€” Ends method.
- `}` â€” Ends class.

Reason: M1 required an audit log pipeline. The interceptor guarantees audit metadata and audit rows are written centrally, so controllers/services cannot forget them.


---

## Commit `00da140` â€” `feat(core): add currency and application setting entities with EF configuration`

### `src/MiniERP.Domain/Entities/Core/Currency.cs`
- `using MiniERP.Domain.Common;` â€” Imports base entity interfaces/classes.
- `namespace MiniERP.Domain.Entities.Core;` â€” Places currency in Core domain module.
- `/// <summary>` â€” Starts XML documentation.
- `/// Currency master data. Global (not company-scoped) so all legal entities can reference the same ISO codes.` â€” Explains why it is global (shared ISO codes).
- `/// </summary>` â€” Ends doc.
- `public sealed class Currency : AuditableEntity, IAggregateRoot` â€” Sealed aggregate root with audit fields; not company-scoped by design.
- `{` â€” Opens class.
- `    public string Code { get; private set; } = string.Empty;` â€” ISO code (e.g. KWD); private setter enforces invariants through methods.
- `    public string Name { get; private set; } = string.Empty;` â€” Display name.
- `    public string Symbol { get; private set; } = string.Empty;` â€” Currency symbol.
- `    public int DecimalPlaces { get; private set; } = 3;` â€” Precision for amounts; default 3 fits KWD.
- `    public bool IsActive { get; private set; } = true;` â€” Soft-active flag.
- `    public bool IsBaseCurrency { get; private set; }` â€” Marks base currency for reporting.
- `    private Currency() { }` â€” Private parameterless constructor for EF Core materialization.
- `    public Currency(string code, string name, string symbol, int decimalPlaces = 3, bool isActive = true, bool isBaseCurrency = false)` â€” Public constructor for valid creation.
- `    {` â€” Opens constructor.
- `        Update(code, name, symbol, decimalPlaces, isActive, isBaseCurrency);` â€” Reuses validation/normalization logic.
- `    }` â€” Ends constructor.
- `    public void Update(string code, string name, string symbol, int decimalPlaces, bool isActive, bool isBaseCurrency)` â€” Central mutation method.
- `    {` â€” Opens method.
- `        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Currency code is required.", nameof(code));` â€” Validates required code.
- `        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Currency name is required.", nameof(name));` â€” Validates required name.
- `        if (decimalPlaces is < 0 or > 8) throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "Decimal places must be between 0 and 8.");` â€” Guards precision range.
- `        Code = code.Trim().ToUpperInvariant();` â€” Normalizes ISO code.
- `        Name = name.Trim();` â€” Trims name.
- `        Symbol = (symbol ?? string.Empty).Trim();` â€” Handles null symbol safely.
- `        DecimalPlaces = decimalPlaces;` â€” Stores precision.
- `        IsActive = isActive;` â€” Stores active flag.
- `        IsBaseCurrency = isBaseCurrency;` â€” Stores base flag.
- `    }` â€” Ends method.
- `    public void SetBaseCurrency(bool isBaseCurrency) => IsBaseCurrency = isBaseCurrency;` â€” Small focused method used when clearing other base currencies.
- `}` â€” Ends class.

Reason: Finance/master data needs currencies; a domain method centralizes validation so controllers canâ€™t persist invalid codes.

### `src/MiniERP.Domain/Entities/System/ApplicationSetting.cs`
- `using MiniERP.Domain.Common;` â€” Imports base entity.
- `namespace MiniERP.Domain.Entities.System;` â€” System-scope setting.
- `/// <summary>` â€” Doc start.
- `/// Global application setting. Sensitive values are flagged for UI masking and audit caution.` â€” Explains sensitivity flag.
- `/// </summary>` â€” Doc end.
- `public sealed class ApplicationSetting : AuditableEntity` â€” Auditable entity (not aggregate root yet, simple config row).
- `{` â€” Opens class.
- `    public string Key { get; private set; } = string.Empty;` â€” Unique setting key.
- `    public string Value { get; private set; } = string.Empty;` â€” Setting value.
- `    public string? Description { get; private set; }` â€” Optional description.
- `    public bool IsSensitive { get; private set; }` â€” Controls UI masking.
- `    private ApplicationSetting() { }` â€” EF constructor.
- `    public ApplicationSetting(string key, string value, string? description = null, bool isSensitive = false)` â€” Creation constructor.
- `    {` â€” Opens.
- `        Update(value, description, isSensitive);` â€” Sets mutable fields/normalization.
- `        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Setting key is required.", nameof(key));` â€” Validates key.
- `        Key = key.Trim();` â€” Stores trimmed key.
- `    }` â€” Ends.
- `    public void Update(string value, string? description, bool isSensitive)` â€” Updates mutable fields.
- `    {` â€” Opens.
- `        Value = value ?? string.Empty;` â€” Null-safe value.
- `        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();` â€” Normalizes optional description.
- `        IsSensitive = isSensitive;` â€” Stores sensitivity.
- `    }` â€” Ends.
- `}` â€” Ends class.

Reason: Provides a simple, auditable configuration store for system-level values without hardcoding.


---

## Commit `a2c4ef6` â€” `feat(masterdata): add core and inventory domain entities with EF mappings`

### `src/MiniERP.Domain/Enums/ProductType.cs`
- `namespace MiniERP.Domain.Enums;` â€” Puts enums in a dedicated namespace.
- `public enum ProductType` â€” Defines product behavior/type.
- `{` â€” Opens enum.
- `    Item = 0,` â€” Stocked/physical item.
- `    Service = 1` â€” Service/non-stock item (future logic can branch on this).
- `}` â€” Ends enum.

Reason: AX distinguishes item/service; we need this early for product behavior and reporting.

### `src/MiniERP.Domain/Entities/Core/UnitOfMeasure.cs` (line by line)
- `using MiniERP.Domain.Common;` â€” Base types.
- `namespace MiniERP.Domain.Entities.Core;` â€” Core module.
- `/// <summary> ... Unit of measure ... Global master data ... </summary>` â€” Documents global scope.
- `public sealed class UnitOfMeasure : AuditableEntity, IAggregateRoot` â€” Aggregate root; auditable.
- `public string Code { get; private set; } = string.Empty;` â€” Unique code (PCS/KG).
- `public string Name { get; private set; } = string.Empty;` â€” Friendly name.
- `public bool IsActive { get; private set; } = true;` â€” Active flag.
- `private UnitOfMeasure() { }` â€” EF constructor.
- `public UnitOfMeasure(string code, string name, bool isActive = true)` â€” Creation.
- `=> Update(code, name, isActive);` â€” Reuse validation.
- `public void Update(string code, string name, bool isActive)` â€” Mutation with validation.
- Validates code/name not empty; normalizes code to upper invariant and trims name; sets active.

Reason: Units are referenced by products/transactions and must be consistent.

### `src/MiniERP.Domain/Entities/Core/ProductCategory.cs`
- Inherits `CompanyEntity, IAggregateRoot` â€” company-scoped because categories can differ per legal entity.
- Properties: `Code`, `Name`, `Description`, `IsActive`.
- Constructor validates `companyId` and `dataAreaId`, stores scope, then calls `Update`.
- `Update` validates code/name, normalizes code, trims fields, nulls empty description.

Reason: Supports grouping/reporting while preserving company isolation.

### `src/MiniERP.Domain/Entities/Core/Product.cs`
- Inherits `CompanyEntity, IAggregateRoot` â€” company-owned product master.
- Holds product number, names, type, category FK, unit FK, currency/prices, active flag.
- Constructor sets scope and defaults type then delegates to `Update`.
- `Update` validates required fields and non-negative prices; normalizes codes/currency; trims strings.
- Prices are nullable decimals (not all products need both prices now).

Reason: Central master record for procurement/sales/inventory; inactive flag is the hook for â€œcannot be used in new transactionsâ€.

### `src/MiniERP.Domain/Entities/Core/Customer.cs`
- Company-scoped master with account number, contact fields, currency, payment terms, credit limit, active.
- `Update` validates required fields and non-negative numeric values.
- `NormalizeOptional` helper converts blank strings to null to keep DB clean.

Reason: Needed for sales/AR and future credit-limit checks.

### `src/MiniERP.Domain/Entities/Core/Vendor.cs`
- Same pattern as customer but without credit limit (not needed for M2).
- Validates account/name/payment terms and normalizes optional fields.

Reason: Needed for procurement/AP.

### `src/MiniERP.Domain/Entities/Inventory/Warehouse.cs`
- Company-scoped warehouse/site with code and name.
- Validates and normalizes code.

Reason: Inventory/location structure depends on warehouses.

### `src/MiniERP.Domain/Entities/Inventory/Location.cs`
- Company-scoped location tied to `WarehouseId`.
- Validates company, data area, warehouse id, code, name.

Reason: Supports warehouse bin/location tracking per AX-inspired model.

### EF configurations (Core/Inventory)
- `UnitOfMeasureConfiguration` â€” table `Core.UnitsOfMeasure`; unique `Code`; max lengths; rowversion.
- `ProductCategoryConfiguration` â€” table `Core.ProductCategories`; unique `(CompanyId, Code)`; FK to Company (Restrict).
- `ProductConfiguration` â€” table `Core.Products`; unique `(CompanyId, ProductNumber)`; indexes for name/active; FKs to Company/Category/Unit; decimal precision for prices.
- `CustomerConfiguration` â€” unique `(CompanyId, AccountNumber)`; FK to Company.
- `VendorConfiguration` â€” unique `(CompanyId, AccountNumber)`; FK to Company.
- `WarehouseConfiguration` â€” table `Inventory.Warehouses`; unique `(CompanyId, WarehouseCode)`.
- `LocationConfiguration` â€” table `Inventory.Locations`; unique `(CompanyId, WarehouseId, LocationCode)`; FK to Company and Warehouse.

Reason: Enforces data integrity at the database level (company isolation, uniqueness, valid references) instead of relying only on UI validation.

### `src/MiniERP.Infrastructure/Persistence/MiniErpDbContext.cs` changes
- Added `using` for `MiniERP.Domain.Entities.Core` and `MiniERP.Domain.Entities.Inventory`.
- Added DbSets: `UnitsOfMeasure`, `ProductCategories`, `Products`, `Customers`, `Vendors`, `Warehouses`, `Locations`.

Reason: Exposes master-data entities to EF Core and query code.


---

## Commit `fe19c9b` â€” `feat(data): add master data migration for products partners and warehouses`

### `src/MiniERP.Infrastructure/Persistence/Migrations/20261207151409_MasterData.cs` (generated, by section)
- `Up` creates `Core.UnitsOfMeasure` table (global UOMs).
- Creates `Core.ProductCategories` with FK to `System.Companies` (company-scoped categories).
- Creates `Core.Customers` and `Core.Vendors` with company FK and money/terms columns.
- Creates `Inventory.Warehouses` (company-scoped) and `Inventory.Locations` (scoped to company + warehouse).
- Creates `Core.Products` with FKs to Company, Category (nullable), and UnitOfMeasure.
- Creates unique indexes enforcing per-company business keys (`ProductNumber`, `AccountNumber`, `WarehouseCode`, `LocationCode` per warehouse, etc.).
- `Down` drops tables in reverse FK order.

Reason: Persists Milestone 2 master-data schema with DB-level integrity.

## Commit `27cf07c` â€” `feat(masterdata): add master data CRUD screens and navigation`

### `src/MiniERP.Web/ViewModels/MasterDataViewModels.cs`
- Defines list/row/edit view models for Units, Product Categories, Products, Customers, Vendors, Warehouses, Locations.
- Uses DataAnnotations (`Required`, `StringLength`, `Range`, `EmailAddress`, `Display`) for server-side/UI validation.
- Uses `SelectOption(long Id, string Label)` records for dropdowns.
- Keeps edit models UI-specific (separate from domain entities) to avoid over-posting and keep domain invariants in domain.

### Controllers (Units/ProductCategories/Products/Customers/Vendors/Warehouses/Locations)
- Each controller is protected by a permission policy (`[Authorize(Policy = "Permission:...")]`).
- Company-scoped controllers resolve active company from `ICompanyContextService` and load company DataAreaId from DB; they redirect to company selection if missing.
- Queries always filter by `CompanyId` (server-side company isolation).
- Create checks duplicates using normalized business keys (uppercased code/account/product number).
- Edit loads entity by `RecId` AND `CompanyId` to prevent cross-company access.
- Product/location controllers validate foreign keys belong to the same company and are active.
- Product/location controllers populate dropdown options only from active, same-company records (or global active units).

Reason: Implements M2 CRUD with the same server-side security and company-isolation rules established in M1.

### Views (`Views/Units|ProductCategories|Products|Customers|Vendors|Warehouses|Locations`)
- Index pages: list records, show status badges, provide New/Edit actions, show company-selection warning.
- Edit pages: post to Create/Edit, show validation summary/field errors, make business keys read-only after creation, include anti-forgery token via normal form tag helpers.
- Product edit includes category/unit dropdowns and inactive-product note.
- Locations index supports warehouse filter; warehouse index links to Locations.

Reason: Minimal but usable AX-style maintenance screens; business keys immutable after create to avoid breaking references.

### `src/MiniERP.Web/Views/Shared/_Layout.cshtml`
- Adds permission checks for master-data permissions.
- Adds a "Master data" nav dropdown visible only when the user has at least one related permission.
- Menu links are rendered per permission (least privilege).

Reason: Users should only see screens they are authorized to use.

## Commit `2b63da6` â€” `feat(masterdata): seed demo master data for default company`

### `src/MiniERP.Web/Infrastructure/MasterDataSeeder.cs`
- Seeds global units (`PCS`, `EA`, `KG`, `BOX`) if missing.
- Seeds demo USMF categories/products/customers/vendors/warehouses/locations only when absent.
- Uses domain constructors/methods so seeded data passes the same validation rules.

### `src/MiniERP.Web/Infrastructure/WebAppBootstrap.cs`
- Calls `MasterDataSeeder.SeedAsync` after system seeding in Development.

Reason: Gives a usable demo dataset for manual testing and future milestone scenarios.

## Commit `0df988d` â€” `test(domain): cover master data entity validation and normalization`

### `tests/MiniERP.UnitTests/Domain/MasterDataEntityTests.cs`
- Verifies Product normalizes number/name/currency and rejects negative prices.
- Verifies Customer/Vendor require account number/name and normalize values.
- Verifies Warehouse/Location normalize codes and reject invalid warehouse linkage.

Reason: Protects core invariants that controllers and future workflows depend on.

## Verification evidence

- `dotnet build MiniERP.slnx` â€” succeeded (warnings only from existing package vulnerability advisories).
- `dotnet test MiniERP.slnx` â€” passed: 10 unit, 5 integration, 2 architecture (17 total).

## Milestone 2 status (A-G)

- A. Domain entities/enums: done.
- B. EF configurations + DbSets: done.
- C. Migration: done.
- D. Permissions + navigation: done.
- E. CRUD controllers/view models/views: done.
- F. Demo seed data: done.
- G. Unit tests + verification: done.

M2 remaining hardening (next): dedicated integration tests for master-data CRUD + company isolation and SQL Server-backed constraint/concurrency tests.

### `tests/MiniERP.IntegrationTests/Web/MasterDataTests.cs` (line by line)
- `using System.Net;` â€” For HTTP status assertions.
- `using System.Text.RegularExpressions;` â€” For extracting anti-forgery token from HTML.
- `using Microsoft.EntityFrameworkCore;` â€” For DB setup/queries.
- `using Microsoft.Extensions.DependencyInjection;` â€” For creating scopes.
- `using MiniERP.Domain.Entities.Core;` â€” Uses `Product`/`UnitOfMeasure` for test data setup.
- `using MiniERP.Infrastructure.Persistence;` â€” Accesses DbContext.
- `namespace MiniERP.IntegrationTests.Web;` â€” Integration test namespace.
- `public sealed class MasterDataTests : IClassFixture<MiniErpWebApplicationFactory>` â€” Test class using shared test factory.
- `private static readonly Regex TokenRegex = ...` â€” Compiled regex to find hidden anti-forgery token value.
- `private readonly MiniErpWebApplicationFactory _factory;` â€” Stores factory.
- Constructor stores factory.
- `Admin_CanCreateCustomer_InActiveCompany_AndItIsListed` test:
  - Seeds base foundation data (admin/company/roles).
  - Creates HTTP client with redirects disabled so we can assert redirects.
  - Signs in and selects USMF company.
  - GETs create form to obtain anti-forgery token.
  - POSTs a valid customer payload including token.
  - Asserts redirect to `/Customers`.
  - GETs index and asserts created account number/name appear.
- `CompanyScope_PreventsEditingForeignCompanyProduct` test:
  - Seeds foundation data.
  - Creates a product in the foreign company directly in DB (simulates data existing outside active company).
  - Signs in as admin but selects USMF.
  - Requests edit page for foreign product id.
  - Asserts `NotFound` (controller scopes query by active company).
- `SignInAndSelectCompanyAsync` helper:
  - Loads login page, extracts token, posts credentials, asserts redirect.
  - Looks up company id by DataAreaId.
  - Loads company selection page, extracts token, posts selected company, asserts redirect.
- `ExtractToken` helper:
  - Matches regex and fails test with clear message if token missing.

Reason: Proves M2 screens work end-to-end and company isolation is enforced server-side (not just by hiding UI).


## Milestone 3 - Procurement (in progress)

### Goal / scope delivered in this slice
- Added the first Procurement vertical slice: company-scoped Purchase Orders with lines, draft editing, and status workflow actions (Submit/Approve/Reject/Confirm/Cancel).
- This covers the PO/lines core from M3; requisitions, product receipts/GRN, partial receiving, and vendor invoice matching remain.

### A. Domain model (`feat(procurement): add purchase order domain model and EF mappings` / `263b62a`)

#### `src/MiniERP.Domain/Enums/PurchaseOrderStatus.cs` (line by line)
- `namespace MiniERP.Domain.Enums;` - Domain enums namespace.
- Declares `public enum PurchaseOrderStatus`.
- `Draft = 0` - editable initial state.
- `Submitted = 1` - submitted for approval; no longer editable.
- `Approved = 2` - approved, ready for confirmation.
- `Rejected = 3` - rejected by approver.
- `Confirmed = 4` - confirmed PO (terminal for cancellation in current rules).
- `Cancelled = 5` - cancelled.

#### `src/MiniERP.Domain/Entities/Procurement/PurchaseOrder.cs` (line by line)
- Usings import base/entity + enum types.
- `PurchaseOrder : CompanyEntity, IAggregateRoot` - company-scoped aggregate root.
- `_lines` private list holds order lines; `Lines` exposes read-only collection.
- Header properties: `OrderNumber`, `VendorId`, `OrderDate`, `RequestedDeliveryDate`, `CurrencyCode`, `Status` (default Draft), `Notes`, `TotalAmount`.
- Private ctor for EF.
- Public ctor validates company/data area/order number/vendor/currency, normalizes `DataAreaId`/`OrderNumber`/`CurrencyCode`, sets `OrderDate.Date`, sets `Status = Draft`.
- `UpdateHeader(...)` enforces draft-only (`EnsureDraft()`), validates vendor/currency, normalizes values, trims notes (null when blank).
- `ReplaceLines(...)` enforces draft-only, clears existing lines, recreates lines with 1-based `LineNumber`, then calls `RecalculateTotal()`.
- `Submit()` enforces draft, rejects empty orders, sets status Submitted.
- `Approve()` allows only Submitted -> Approved.
- `Reject()` allows only Submitted -> Rejected.
- `Confirm()` allows only Approved -> Confirmed.
- `Cancel()` blocks Confirmed/already Cancelled; allows cancel from other states.
- `RecalculateTotal()` sums `LineAmount`.
- `EnsureDraft()` throws if not Draft (protects header/line edits).

#### `src/MiniERP.Domain/Entities/Procurement/PurchaseOrderLine.cs` (line by line)
- `PurchaseOrderLine : CompanyEntity` - company-scoped line entity.
- Properties: `PurchaseOrderId`, `LineNumber`, `ProductId`, `Quantity`, `UnitPrice`, `LineAmount`.
- Private ctor for EF.
- Public ctor validates IDs/line number/quantity/price, normalizes `DataAreaId`, computes `LineAmount = Quantity * UnitPrice`.

### B. EF mappings + DbContext (`263b62a`)

#### `src/MiniERP.Infrastructure/Persistence/Configurations/Procurement/PurchaseOrderConfiguration.cs`
- Maps to `Procurement.PurchaseOrders`.
- Key `RecId` identity; required/max lengths for `DataAreaId`, `OrderNumber`, `CurrencyCode`, `Notes`, audit fields; rowversion token.
- Decimal precision `19,4` for `TotalAmount`.
- Unique index `(CompanyId, OrderNumber)`; query indexes on `(CompanyId, VendorId, OrderDate)` and `(CompanyId, Status)`.
- FK to Company and Vendor (`Restrict` delete).
- One-to-many `Lines` with cascade delete; navigation uses field access mode.

#### `src/MiniERP.Infrastructure/Persistence/Configurations/Procurement/PurchaseOrderLineConfiguration.cs`
- Maps to `Procurement.PurchaseOrderLines`.
- Precision `19,4` for quantity/price/amount; rowversion/audit/DataAreaId config.
- Unique index `(PurchaseOrderId, LineNumber)`; index `(CompanyId, ProductId)`.
- FK to Company and Product (`Restrict`).

#### `src/MiniERP.Infrastructure/Persistence/MiniErpDbContext.cs`
- Added `using MiniERP.Domain.Entities.Procurement;`.
- Added `DbSet<PurchaseOrder> PurchaseOrders` and `DbSet<PurchaseOrderLine> PurchaseOrderLines`.

#### `src/MiniERP.Application/Common/Security/Permissions.cs`
- Added procurement permissions:
  - `procurement.purchaseorders.read` ("View purchase orders")
  - `procurement.purchaseorders.manage` ("Manage purchase orders")
  - `procurement.purchaseorders.approve` ("Approve purchase orders")
- Registered all three in `Permissions.All` for role-admin/policy registration.

### C. Migration (`feat(data): add procurement purchase order migration` / `49ea55a`)
- Added migration `20261207214047_ProcurementPurchaseOrders` (+ designer + snapshot update).
- Creates `Procurement.PurchaseOrders` and `Procurement.PurchaseOrderLines` tables, indexes, FKs, rowversion/concurrency tokens.

### D. Web UI / workflow (`feat(procurement): add purchase order UI and workflow actions` / `7e91f4f`)

#### `src/MiniERP.Web/ViewModels/PurchaseOrderViewModels.cs`
- `PurchaseOrderListViewModel` / `PurchaseOrderRowViewModel` for index display (order/vendor/date/status/currency/total).
- `PurchaseOrderLineEditModel` with product/qty/unit price input fields and validation attributes.
- `PurchaseOrderEditViewModel` with header fields, line collection, status/display helpers (`IsNew`, `CanEdit`), and option lists for vendor/product selects.
- `ProductOption` record carries product label + optional default purchase price/currency.

#### `src/MiniERP.Web/Controllers/PurchaseOrdersController.cs` (key behavior, line-level summary)
- `[Authorize]` controller with DbContext, company context, number-sequence service, and `IAuthorizationService` injected.
- `Index` (read permission): requires active company; lists company-scoped POs newest-first with vendor name projection.
- `Details` (read permission): loads company-scoped PO with lines; resolves vendor name/product labels; computes `CanManage`/`CanApprove` for action buttons.
- `Create` GET/POST (manage permission): validates active company; validates vendor/products belong to active company and are active; allocates PO number via `INumberSequenceService.NextAsync("PO")`; creates draft PO, applies header/lines, saves.
- `Edit` GET/POST (manage permission): company-scoped load with lines; only Draft editable; validates input; updates header; removes old line rows and replaces lines; saves.
- Workflow actions (POST + antiforgery + permission): `Submit`/`Cancel` require manage; `Approve`/`Reject`/`Confirm` require approve; all execute through `TransitionAsync` which enforces company scope, catches invalid transitions, stores error in TempData, redirects to details.
- Helpers: `ResolveCompanyAsync` (active company + DataAreaId), `ValidateModelAsync` (line presence, active vendor/product checks, company-scope checks), `PopulateOptionsAsync` (active vendor/product dropdowns).

#### `src/MiniERP.Web/Views/PurchaseOrders/Index.cshtml`
- Renders PO table (number/vendor/date/status/currency/total) with "New purchase order" action and details link.

#### `src/MiniERP.Web/Views/PurchaseOrders/Edit.cshtml`
- Draft create/edit form with vendor/date/currency/notes header and editable line rows (product/qty/unit price).
- Includes JS `addPoLine()` to append a new line row client-side using server-rendered product options; server recalculates totals.

#### `src/MiniERP.Web/Views/PurchaseOrders/Details.cshtml`
- Shows PO header, lines, totals, and status badge.
- Renders workflow buttons conditionally by status and permissions (Edit/Submit/Cancel for manage; Approve/Reject/Confirm for approve).

#### `src/MiniERP.Web/Views/Shared/_Layout.cshtml`
- Adds `canPurchaseOrders` (PurchaseOrdersRead policy check).
- Adds "Procurement" nav dropdown with "Purchase orders" link when permitted.

### E. Tests (`test(procurement): cover purchase order rules and company isolation` / `a26ad79`)

#### `tests/MiniERP.UnitTests/Domain/PurchaseOrderTests.cs`
- `NewPurchaseOrder_IsDraft_AndNormalizesValues` - checks defaults/normalization.
- `ReplaceLines_RecalculatesTotal_AndNumbersLines` - verifies line numbering and total.
- `StatusTransitions_FollowRules` - verifies Draft->Submitted->Approved->Confirmed and blocks cancel after confirm.
- `CannotSubmitWithoutLines_OrEditAfterSubmit` - verifies business-rule guards.

#### `tests/MiniERP.IntegrationTests/Web/PurchaseOrderTests.cs`
- `Admin_CanCreateDraftPurchaseOrder_AndItIsListed` - signs in/selects USMF, creates PO via real HTTP form POST, asserts redirect/details content and DB state (Draft, total, one line).
- `CompanyScope_PreventsViewingForeignCompanyPurchaseOrder` - creates PO in foreign company, asserts USMF user gets NotFound.
- Helpers seed/select company and extract antiforgery token (same pattern as master-data tests).

## Verification evidence (M3 slice)

- `dotnet build src/MiniERP.Web/MiniERP.Web.csproj` - passed (0 errors; existing NuGet vulnerability warnings only).
- `dotnet build MiniERP.slnx` - passed (0 errors; warnings only).
- `dotnet test tests/MiniERP.UnitTests/MiniERP.UnitTests.csproj` - passed (14/14).
- `dotnet test tests/MiniERP.IntegrationTests/MiniERP.IntegrationTests.csproj --filter FullyQualifiedName~PurchaseOrderTests` - passed (2/2) after fixing test setup to create vendor/product when missing.
- `dotnet test MiniERP.slnx` - passed: 14 unit, 9 integration, 2 architecture (25 total).

## M3 status (lettered)

- A. PO domain model + status rules: done.
- B. EF mappings + DbSets + migration: done.
- C. Permissions + navigation: done.
- D. PO CRUD/workflow UI (company-scoped): done.
- E. Unit/integration tests for PO slice: done.
- F. Requisitions: not started.
- G. Product receipts / GRN + partial receiving: not started.
- H. Vendor invoice matching: not started.
- I. Approval/workflow engine integration (beyond simple status actions): not started.

### G. Product receipts / GRN + partial receiving (implemented)

#### Domain (`5007345`)
- `PurchaseOrderStatus` extended with `PartiallyReceived = 6`, `Received = 7`.
- `PurchaseOrderLine` gained `ReceivedQuantity`, `ApplyReceipt(quantity)` (validates >0 and not over ordered), and `RemainingQuantity`.
- `PurchaseOrder.ApplyReceipt(lineId, quantity)` enforces status must be Confirmed/PartiallyReceived, finds line, applies receipt, then sets status to `Received` or `PartiallyReceived` based on remaining quantities.
- `PurchaseOrder.Cancel()` now also blocks cancellation for PartiallyReceived/Received orders.
- Added `ProductReceipt` aggregate (company-scoped) with `ReceiptNumber`, `PurchaseOrderId`, `VendorId`, `ReceiptDate`, `WarehouseId`, `Notes`, and receipt lines.
- Added `ProductReceiptLine` (company-scoped) with `PurchaseOrderLineId`, `ProductId`, `Quantity` and validation.

#### EF / migration (`5007345`, `ceb7d50`)
- Updated `PurchaseOrderLineConfiguration` to map `ReceivedQuantity` (`decimal(19,4)`).
- Added `ProductReceiptConfiguration` / `ProductReceiptLineConfiguration` (Procurement schema tables `ProductReceipts`, `ProductReceiptLines`, unique receipt number per company, unique PO-line per receipt, restrict FKs to company/PO/vendor/warehouse/product/PO line).
- Registered `ProductReceipts`/`ProductReceiptLines` DbSets in `MiniErpDbContext`.
- Migration `20261207224600_ProcurementProductReceipts` adds receipt tables and `ReceivedQuantity` column.

#### Permissions / seeding
- Added permissions `procurement.productreceipts.read` and `procurement.productreceipts.manage` (and fixed `Permissions.cs` to retain `ClaimType`/`AppRoles` after accidental omission during edit; amended into `ceb7d50` before push).
- Seeder now ensures `GRN` number sequence exists for USMF.

#### Web UI (`9f6b4a1`)
- `ProductReceiptViewModels.cs`: create/list/details view models; per-line `ReceiveNow` input with ordered/received/remaining display.
- `ProductReceiptsController`: company-scoped Index/Details/Create (GET/POST). Create validates active company, PO is Confirmed/PartiallyReceived, warehouse belongs to company, receipt quantities >0 and <= remaining; allocates GRN number; applies receipt to PO lines and posts receipt atomically via one `SaveChangesAsync()`.
- Views: `ProductReceipts/Index.cshtml`, `Create.cshtml`, `Details.cshtml`.
- `PurchaseOrders/Details.cshtml` shows received/remaining columns and a "Receive goods" button when status is Confirmed/PartiallyReceived and user has receipt-manage permission.
- `PurchaseOrdersController.Details` sets `ViewBag.CanReceive`.
- `_Layout.cshtml` adds Product receipts nav link under Procurement.

#### Tests (`9f6b4a1`, `5822f73`)
- `tests/MiniERP.UnitTests/Domain/ProductReceiptTests.cs`: partial-then-full receipt updates line quantities and PO status; rejects over-receipt and receiving unconfirmed PO.
- `tests/MiniERP.IntegrationTests/Web/ProductReceiptTests.cs`: admin posts partial receipt via HTTP form; asserts redirect/details and DB state (PO PartiallyReceived, line received qty, receipt row). Also verifies cross-company receipt details returns NotFound.

#### Verification evidence (GRN slice)
- `dotnet build src/MiniERP.Web/MiniERP.Web.csproj` - passed (0 errors, warnings only).
- `dotnet test tests/MiniERP.UnitTests/MiniERP.UnitTests.csproj --filter ProductReceiptTests` - passed (2/2).
- `dotnet test tests/MiniERP.IntegrationTests/MiniERP.IntegrationTests.csproj --filter ProductReceiptTests` - passed (2/2).
- `dotnet test MiniERP.slnx` - passed: 16 unit, 11 integration, 2 architecture (29 total).

### H. Vendor invoice matching (implemented)

#### Domain (`c76a8c7`)
- Added `VendorInvoiceStatus` (Draft/Posted/Cancelled) and `PurchaseOrderStatus.Invoiced`.
- `PurchaseOrderLine` gained `InvoicedQuantity`, `ApplyInvoice(quantity)` (cannot invoice more than received), and `RemainingToInvoiceQuantity`.
- `PurchaseOrder.ApplyInvoice(lineId, quantity)` allows invoicing only when PO is PartiallyReceived/Received/Invoiced; applies line invoice; marks PO `Invoiced` when all lines fully received and fully invoiced.
- `PurchaseOrder.Cancel()` blocks cancellation for invoiced orders.
- Added `VendorInvoice` + `VendorInvoiceLine` entities. `VendorInvoice.AddLine` validates draft/duplicate line and recalculates total; `Post()` marks invoice posted.

#### EF / migration (`c76a8c7`)
- Added `InvoicedQuantity` mapping on PO lines.
- Added `VendorInvoiceConfiguration` / `VendorInvoiceLineConfiguration` (Procurement schema, unique internal invoice number per company, unique PO line per vendor invoice, restrict FKs).
- Added DbSets for vendor invoices/lines.
- Migration `20261207230257_ProcurementVendorInvoices`.

#### Permissions / seeding
- Added `procurement.vendorinvoices.read/manage` permissions.
- Seeder ensures `VI` number sequence exists.

#### Web UI (`09878a6`)
- `VendorInvoiceViewModels`, `VendorInvoicesController` (company-scoped list/details/create-post). Posting validates company/PO status, vendor invoice number, quantities <= received-uninvoiced, allocates `VI` number, applies PO line invoice matching, posts invoice atomically.
- Views: `VendorInvoices/Index|Create|Details.cshtml`.
- PO details shows invoiced/remaining-to-invoice columns and "Create vendor invoice" action when eligible; nav includes Vendor invoices.

#### Tests (`09878a6`, `27f348e`)
- `VendorInvoiceMatchingTests`: full/partial invoice matching updates status/quantities; rejects over-invoicing.
- `VendorInvoiceTests` integration: posts vendor invoice via form, asserts PO becomes Invoiced and invoice posted/matched; cross-company invoice details returns NotFound.

#### Verification evidence (invoice slice)
- `dotnet build src/MiniERP.Web/MiniERP.Web.csproj` - passed (0 errors).
- Targeted unit/integration tests passed (2 + 2).
- `dotnet test MiniERP.slnx` - passed: 18 unit, 13 integration, 2 architecture (33 total).

## M3 status summary
- Delivered for phase 3: PO CRUD + approval/status actions, product receipts/GRN with partial receiving, vendor invoice matching (3-way quantity control: ordered/received/invoiced), company scoping, permissions, tests.
- Not implemented (deferred): purchase requisitions, vendor payment records, configurable over-receipt exceptions, tax/discount/pricing rules, workflow-engine-driven approvals.

## 2026-12-08 - Milestone 4 (Inventory) core implementation

### M4-A Inventory domain/service foundation (4ae5940, pre-existing local)
- src/MiniERP.Domain/Enums/InventoryTransactionType.cs: added inventory transaction type enum (Receipt, Issue, Adjustment, TransferIn, TransferOut).
- src/MiniERP.Domain/Enums/InventoryReservationStatus.cs: added reservation status enum (Active, Released, Consumed).
- src/MiniERP.Domain/Entities/Inventory/InventoryOnHand.cs: added company-scoped on-hand aggregate per product/warehouse(/location) with ApplyQuantityDelta, Reserve, ReleaseReservation, ConsumeReservation guard rules preventing negative available/on-hand.
- src/MiniERP.Domain/Entities/Inventory/InventoryTransaction.cs: added immutable inventory ledger transaction entity (date, type, quantity, reference type/id/number, notes).
- src/MiniERP.Domain/Entities/Inventory/InventoryReservation.cs: added reservation entity linked to product/warehouse and external reference.
- src/MiniERP.Application/Common/Interfaces/IInventoryService.cs: added service contract for ReceiveAsync, IssueAsync, AdjustAsync, TransferAsync, ReserveAsync.
- src/MiniERP.Infrastructure/Services/InventoryService.cs: implemented posting logic; creates/updates InventoryOnHand row and appends InventoryTransaction rows; transfer posts paired out/in transactions; reserve validates available quantity and increments reserved quantity.
- src/MiniERP.Infrastructure/DependencyInjection.cs: registered IInventoryService -> InventoryService.

### M4-B Procurement receipt -> inventory posting (44b3dd7, pre-existing local)
- src/MiniERP.Web/Controllers/ProductReceiptsController.cs: after GRN line validation/PO received-qty updates, resolves PO DataAreaId and calls _inventory.ReceiveAsync(...) per received line (reference ProductReceipt), then saves once so receipt + inventory ledger/on-hand commit atomically.

### M4-C EF persistence/migration (c3d957b, pre-existing local)
- src/MiniERP.Infrastructure/Persistence/MiniErpDbContext.cs: added DbSet<InventoryOnHand>, DbSet<InventoryTransaction>, DbSet<InventoryReservation>.
- src/MiniERP.Infrastructure/Persistence/Configurations/Inventory/*Configuration.cs: added EF mappings/indexes/precision for on-hand, transactions, reservations.
- src/MiniERP.Infrastructure/Persistence/Migrations/20261207232152_InventoryLedger.*: migration creating inventory ledger/reservation/on-hand tables.

### M4-D Permissions (8865e9c, pre-existing local)
- src/MiniERP.Application/Common/Security/Permissions.cs: added inventory permissions (Inventory.OnHand.View, Inventory.Transactions.View, Inventory.Adjustments.Manage, Inventory.Transfers.Manage, Inventory.Reservations.Manage) and included in All.

### M4-E Inventory UI + nav + tests (9958e0d)
- src/MiniERP.Web/ViewModels/InventoryViewModels.cs: added view models for on-hand rows/list, transaction rows/list, adjustment form, transfer form, reservation rows/list, reserve form (with product/warehouse select options and validation attributes).
- src/MiniERP.Web/Controllers/InventoryController.cs:
  - injected MiniErpDbContext, ICompanyContextService, IInventoryService.
  - OnHand (GET, Inventory.OnHand.View): company-scoped query joining on-hand to product/warehouse; computes available = on-hand - reserved.
  - Transactions (GET, Inventory.Transactions.View): company-scoped latest 500 ledger rows joined to product/warehouse.
  - Adjust (GET/POST, Inventory.Adjustments.Manage): loads options, validates model, calls AdjustAsync, saves, redirects with TempData; catches domain/arg errors into ModelState.
  - Transfer (GET/POST, Inventory.Transfers.Manage): validates and posts transfer via TransferAsync.
  - Reservations/Reserve (GET/POST, Inventory.Reservations.Manage): lists reservations and posts manual reservation via ReserveAsync.
  - helper methods resolve active company/DataAreaId and build active product/warehouse option lists (company-filtered).
- src/MiniERP.Web/Views/Inventory/OnHand.cshtml: on-hand table (product, warehouse, on-hand/reserved/available) + TempData alerts.
- src/MiniERP.Web/Views/Inventory/Transactions.cshtml: transaction ledger table (date/type/product/warehouse/qty/reference/notes).
- src/MiniERP.Web/Views/Inventory/Adjust.cshtml: adjustment form (product/warehouse/delta/reason/reference) with validation summary/scripts.
- src/MiniERP.Web/Views/Inventory/Transfer.cshtml: transfer form (product/from/to/qty/reference/notes) with validation.
- src/MiniERP.Web/Views/Inventory/Reservations.cshtml: reservations list + "New reservation" action.
- src/MiniERP.Web/Views/Inventory/Reserve.cshtml: reserve form (product/warehouse/qty/reference type/id).
- src/MiniERP.Web/Views/Shared/_Layout.cshtml: added permission-aware Inventory dropdown (On-hand/Transactions/Adjustment/Transfer/Reservations); added Vendor invoices link in Procurement dropdown.
- 	ests/MiniERP.IntegrationTests/Web/InventoryTests.cs: added integration coverage
  - OnHand_ReturnsOk_ForPermittedUser (admin can view on-hand page)
  - Adjustment_PostsTransaction_AndUpdatesOnHand (POST adjustment creates ledger row and updates on-hand)
  - Transfer_MovesQuantityBetweenWarehouses (transfer moves quantity source->dest)
  - OnHand_IsCompanyScoped_DoesNotLeakOtherCompany (other company product not shown)

### Verification (M4)
- dotnet build MiniERP.slnx passed (0 errors; existing System.Security.Cryptography.Pkcs vulnerability warnings).
- dotnet test tests/MiniERP.IntegrationTests/MiniERP.IntegrationTests.csproj --filter FullyQualifiedName~InventoryTests passed: 4/4.
- Full solution tests were not re-run in this final M4 step (next step before push/M5 should run full dotnet test MiniERP.slnx).

### M4 notes / follow-ups
- Reservation UI currently supports create/list only (release/consume flows deferred; service/domain supports status).
- On-hand is warehouse-level (location dimension exists in entity but not exposed in UI).
- Inventory controller uses direct DbContext reads for lists/options (consistent with existing controllers); service handles posting rules.

## 2026-12-08 - Milestone 5 (Sales) implementation

### M5-A Sales domain and reservation support (ea9dfd1)
- Added sales domain entities/enums:
  - src/MiniERP.Domain/Enums/SalesOrderStatus.cs: Draft, Submitted, Approved, Rejected, Reserved, PartiallyShipped, Shipped, Invoiced, Cancelled.
  - src/MiniERP.Domain/Enums/CustomerInvoiceStatus.cs: Posted, PartiallyPaid, Paid, Cancelled.
  - src/MiniERP.Domain/Entities/Sales/SalesOrder.cs: company-scoped aggregate root; header update/line replacement allowed only in Draft; submit checks non-empty lines and optional credit limit; approve/reject from Submitted; reserve transitions (Approved/Reserved) with line reservation tracking; shipment/invoice transitions enforce shipped-vs-reserved and invoiced-vs-shipped quantity rules; cancel blocked after partial/full shipment or invoicing.
  - src/MiniERP.Domain/Entities/Sales/SalesOrderLine.cs: quantity/discount validation, line amount calculation, reserved/shipped/invoiced quantities, reservation id linkage, remaining/remaining-to-invoice helpers.
  - src/MiniERP.Domain/Entities/Sales/CustomerInvoice.cs + CustomerInvoiceLine.cs: invoice creation from shipped sales lines, totals, due date, posted/partially paid/paid status, payment application guards.
- Added permissions in src/MiniERP.Application/Common/Security/Permissions.cs: sales.salesorders.read/manage/approve, sales.customerinvoices.read/manage.
- Extended inventory reservation support:
  - src/MiniERP.Application/Common/Interfaces/IInventoryService.cs: added ReleaseReservationAsync and ConsumeReservationAsync; ReserveAsync now returns InventoryReservation.
  - src/MiniERP.Domain/Entities/Inventory/InventoryReservation.cs: supports partial consumption (Consume(quantity)) and transitions to Consumed when fully consumed.
  - src/MiniERP.Infrastructure/Services/InventoryService.cs: reserve returns reservation entity; release no-ops if not active; consume validates active/quantity, decrements on-hand reserved quantity, consumes reservation, and writes inventory issue transaction (Shipment issue (reserved)).

### M5-B Sales persistence (8619d87)
- src/MiniERP.Infrastructure/Persistence/MiniErpDbContext.cs: added DbSet<SalesOrder>, DbSet<SalesOrderLine>, DbSet<CustomerInvoice>, DbSet<CustomerInvoiceLine>.
- Added EF configurations:
  - SalesOrderConfiguration: Sales.SalesOrders, unique company/order number, string status, decimal precision, customer/warehouse FKs, lines cascade.
  - SalesOrderLineConfiguration: Sales.SalesOrderLines, unique (SalesOrderId, LineNumber), decimal precision, product FK restrict.
  - CustomerInvoiceConfiguration: Sales.CustomerInvoices, unique company/invoice number, FKs to order/customer, lines cascade.
  - CustomerInvoiceLineConfiguration: Sales.CustomerInvoiceLines, FKs to invoice/sales order line/product restrict.
- Added migration src/MiniERP.Infrastructure/Persistence/Migrations/20261208000111_SalesOrders.cs (+ designer) creating Sales schema/tables/indexes/FKs.

### M5-C Sales web UI / workflow (d776e68, 25c6699)
- src/MiniERP.Web/ViewModels/SalesOrderViewModels.cs: list/edit/details/shipment view models for sales orders and lines.
- src/MiniERP.Web/ViewModels/CustomerInvoiceViewModels.cs: list/details/payment display view models.
- src/MiniERP.Web/Controllers/SalesOrdersController.cs (company-scoped, permission-gated):
  - Index/Details/Create/Edit for draft sales orders (customer/product/warehouse/currency validation; company-scoped lookups).
  - Workflow actions: Submit (credit limit check via customer), Approve/Reject (Submitted only), Cancel.
  - Reserve: requires Approved + default warehouse; creates/uses inventory reservations per line via IInventoryService.ReserveAsync; saves after reserve to obtain reservation RecId; applies reservation to sales line; marks order Reserved; wraps in DB transaction for relational providers (skips transaction for EF InMemory tests).
  - Ship: validates reserved/partially shipped state; posts selected quantities by consuming reservations (ConsumeReservationAsync) and applying shipment quantities to lines; transactional for relational providers.
  - CreateInvoice: creates customer invoice (CI number sequence) from shipped-but-not-invoiced quantities, applies invoice quantities to sales order lines, saves invoice and order state.
  - Cancel hardened after initial delivery: releases active unshipped reservations before cancelling and persists in a transaction when relational.
- src/MiniERP.Web/Controllers/CustomerInvoicesController.cs: company-scoped invoice list/details and RegisterPayment action (permission-gated manage).
- Views:
  - Views/SalesOrders/Index.cshtml, Edit.cshtml, Details.cshtml, Ship.cshtml.
  - Views/CustomerInvoices/Index.cshtml, Details.cshtml (includes payment form).
- src/MiniERP.Web/Views/Shared/_Layout.cshtml: added Sales nav dropdown (Sales orders / Customer invoices) gated by permissions.
- src/MiniERP.Web/Infrastructure/MiniErpWebSeeder.cs: seeds SO and CI number sequences for USMF.

### M5-D Integration test and verification (10a313e)
- Added 	ests/MiniERP.IntegrationTests/Web/SalesOrderTests.cs end-to-end test SalesOrder_FullFlow_ReserveShipInvoicePayment:
  - Seeds data, creates on-hand inventory via inventory service.
  - Creates sales order through MVC endpoint, submits/approves/reserves/ships via HTTP endpoints with antiforgery tokens.
  - Creates customer invoice from sales order and registers payment.
  - Asserts DB state: order Reserved then Invoiced, line reserved/shipped/invoiced quantities, invoice total/paid/status Paid, on-hand reduced and reservation released.
- Debug/fix during M5 verification:
  - Initial failure showed reserve action redirected with "Only approved sales orders..." because reserve updated line reservations then called MarkReserved() which re-validated status; after ApplyReservation set status to Reserved this caused an invalid transition.
  - Fix in SalesOrdersController.Reserve: only call MarkReserved() when status is still Approved (defensive guard); keep transactional save/commit.
  - Integration test was also adjusted during diagnosis and then cleaned to remove temporary HTML debug artifact write.
- Build/test evidence:
  - dotnet test tests/MiniERP.IntegrationTests/MiniERP.IntegrationTests.csproj --filter FullyQualifiedName~SalesOrderTests passed (1/1) after fix.
  - dotnet test MiniERP.slnx passed: 18 unit, 18 integration, 2 architecture (38 total).

### M5 status summary
- Delivered: sales order lifecycle (create/edit/submit/approve/reject/cancel), inventory reservation on reserve, shipment posting consuming reservations, customer invoice creation from shipped quantities, customer payment registration, company scoping/permissions/navigation/tests.
- Deferred: quotations UI/workflow, richer pricing/tax/discount rules, partial invoice UI controls beyond shipped-remaining logic, returns/credit memos, AR ledger posting and finance integration.
## 2026-12-08 - Milestone 6 (Finance) implementation

### M6-A Finance domain + persistence (3729c2)
- Added finance domain: MainAccount (account number/name/type, active/system), GeneralJournal/GeneralJournalLine (draft update/replace lines, balanced validation, post marker), LedgerEntry (posting date/account/debit/credit/source/reference).
- Added enums: MainAccountType, JournalStatus, LedgerEntrySourceType.
- Added EF configurations in src/MiniERP.Infrastructure/Persistence/Configurations/Finance/* (Finance schema tables, keys, precision, FKs, indexes) and DbSets in MiniErpDbContext.
- Added migration 20261208015508_FinanceLedger.

### M6-B Finance UI/workflow (3729c2)
- Added permissions: inance.accounts.manage, inance.journals.read/manage/post, inance.ledger.view.
- Added controllers/views/viewmodels: ChartOfAccounts (CRUD), GeneralJournals (create/edit/details/post; posting creates balanced ledger entries), Ledger (trial balance, AP open vendor invoices, AR open customer invoices, recent ledger entries).
- Updated nav (_Layout.cshtml) and seeder (MiniErpWebSeeder) to expose Finance menu and seed default chart of accounts (1000/1100/1200/2000/2100/3000/4000/5000/6000, JV sequence already present).

### M6-C Verification (3729c2)
- dotnet test tests/MiniERP.IntegrationTests/MiniERP.IntegrationTests.csproj --filter FullyQualifiedName~FinanceJournalTests passed (1/1).
- dotnet test MiniERP.slnx passed: 18 unit, 19 integration, 2 architecture (39 total).

### M6 status summary
- Delivered: chart of accounts, manual general journal posting to immutable ledger entries, trial balance, basic AP/AR views.
- Deferred: dimensions/posting profiles/period control, automatic source-document postings, settlements/payments journals, reversals, multi-currency revaluation.

## 2026-12-08 - Milestone 7 (Workflow & HR) implementation

### M7-A HR + workflow domain and persistence (1166025)
- Added Department, Position, Employee entities (company/data-area, active flags, employee number unique per company) under src/MiniERP.Domain/Entities/HR/.
- Added WorkflowDefinition, WorkflowStep, WorkflowAssignment under src/MiniERP.Domain/Entities/Workflow/ plus enums WorkflowStatus, WorkflowStepType.
- Added EF configurations for both schemas (HR, Workflow) with keys/precision/indexes and FKs; registered DbSets in MiniErpDbContext.
- Generated migration 20261208022032_HrWorkflow.

### M7-B HR + workflow UI (1166025)
- Added permissions hr.manage, workflow.manage, workflow.approve and registered them in Permissions.All so runtime policies exist.
- Added CRUD controllers/views: Departments, Positions, Employees; WorkflowDefinitions (auto creates one approval step); WorkflowAssignments (list + approve/reject with audit metadata).
- Added "Submit to workflow" action on draft purchase order details and SubmitPurchaseOrder endpoint that creates a pending assignment for the active PO workflow definition.
- Added HR / Workflow navigation dropdown gated by the new permissions; fixed markup/layout quoting regression introduced during editing.

### M7-C Verification (1166025)
- WorkflowAssignmentTests.Admin_CanApprovePendingWorkflowAssignment passes.
- dotnet test MiniERP.slnx: 18 unit, 2 architecture, 20 integration (40 total) all pass.

### M7 status summary
- Delivered: departments/positions/employees, workflow definitions with single approval step, pending/approved/rejected assignment tracking, PO submit-to-workflow and approval UI.
- Deferred: multi-step/conditional routing by role, automatic document state transitions from approvals, notifications/delegation.

## 2026-12-08 - Milestone 8 (Reporting & Dashboard) implementation

### M8-A Reports backend (M8 commit)
- Added permission eports.view (+ descriptor registration) so the new pages and nav resolve.
- Added ReportsController with Dashboard, InventoryValuation, ExportInventoryValuation, SalesSummary, PurchasingSummary, FinanceSummary.
- Dashboard aggregates real data: inventory value (on-hand x BasePurchasePrice), open AP (non-cancelled vendor invoices), open AR (total - paid on non-cancelled customer invoices), ledger debit/credit, open PO/SO counts, pending workflow assignments, active employees/products, status groupings, and recent documents.
- Inventory valuation joins InventoryOnHands -> Products/Warehouses/Locations and exports CSV with invariant numeric formatting and proper quoting.

### M8-B Reports UI (M8 commit)
- Added Reports view models (ReportsDashboardViewModel, InventoryValuationRowViewModel, SalesSummaryRowViewModel, PurchasingSummaryRowViewModel, FinanceSummaryViewModel).
- Added Razor views Dashboard, InventoryValuation, SalesSummary, PurchasingSummary, FinanceSummary with totals, status tables, and export button.
- Added Reports nav dropdown gated by eports.view.

### M8-C Verification (M8 commit)
- ReportsTests.Admin_CanViewDashboard_AndExportInventoryValuationCsv passes (dashboard renders KPIs, CSV content type/header verified).
- dotnet test MiniERP.slnx: 18 unit, 2 architecture, 21 integration (41 total) all pass.

### M8 status summary
- Delivered: real-data dashboard KPIs, four operational/financial reports, inventory valuation CSV export.
- Deferred: PDF export, date-range filters, cross-company comparatives, scheduled delivery.

## 2026-12-08 - Milestone 9 (Quality & Deployment) implementation

### M9-A Runtime hardening (M9 commit)
- Added security headers middleware in Program.cs (X-Content-Type-Options: nosniff, X-Frame-Options: DENY, Referrer-Policy: no-referrer, Permissions-Policy).
- HTTPS redirection is now configurable via Security:EnableHttpsRedirection (default true) so plain-HTTP container hosts can opt out; HSTS remains enabled outside Development.
- Added anonymous GET /health returning JSON status based on MiniErpDbContext.Database.CanConnectAsync().
- WebAppBootstrap honors Database:AutoMigrate outside Development (migrate + seed) so containers can bootstrap without running as Development.

### M9-B Packaging & CI (M9 commit)
- Added multi-stage Dockerfile (SDK 11 build -> ASP.NET 10 runtime, port 8080), .dockerignore.
- Added docker-compose.yml with SQL Server 2022, healthcheck, sqldata volume, connection-string/auto-migrate/HTTPS env wiring.
- Added .github/workflows/ci.yml: restore/build/test on main pushes and PRs, plus a container image build job.

### M9-C Docs & verification (M9 commit)
- Rewrote README (feature inventory, demo credentials, Docker, configuration, tests, known deferrals) and added docs/DEPLOYMENT.md.
- Added PlatformHealthTests (anonymous health + security headers).
- Final dotnet test MiniERP.slnx: 18 unit + 2 architecture + 22 integration = 42 passing.

### M9 status summary
- Delivered: hardened web pipeline, health probe, container + compose packaging, CI pipeline, deployment docs, full green test suite.
- Deferred: screenshots, hosted demo, load/performance benchmarking, penetration testing, localization.
