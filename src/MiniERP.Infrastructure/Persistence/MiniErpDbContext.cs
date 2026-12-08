using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Entities.Sales;
using MiniERP.Domain.Entities.Finance;
using MiniERP.Domain.Entities.HR;
using MiniERP.Domain.Entities.Workflow;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Identity;

namespace MiniERP.Infrastructure.Persistence;

public sealed class MiniErpDbContext : IdentityDbContext<ApplicationUser>
{
    public MiniErpDbContext(DbContextOptions<MiniErpDbContext> options) : base(options) { }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<UserCompany> UserCompanies => Set<UserCompany>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<NumberSequence> NumberSequences => Set<NumberSequence>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<ApplicationSetting> ApplicationSettings => Set<ApplicationSetting>();

    // Core master data
    public DbSet<UnitOfMeasure> UnitsOfMeasure => Set<UnitOfMeasure>();
    public DbSet<ProductCategory> ProductCategories => Set<ProductCategory>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Vendor> Vendors => Set<Vendor>();

    // Inventory
    public DbSet<Warehouse> Warehouses => Set<Warehouse>();
    public DbSet<Location> Locations => Set<Location>();
    public DbSet<InventoryTransaction> InventoryTransactions => Set<InventoryTransaction>();
    public DbSet<InventoryOnHand> InventoryOnHands => Set<InventoryOnHand>();
    public DbSet<InventoryReservation> InventoryReservations => Set<InventoryReservation>();

    // Procurement
    public DbSet<PurchaseOrder> PurchaseOrders => Set<PurchaseOrder>();
    public DbSet<PurchaseOrderLine> PurchaseOrderLines => Set<PurchaseOrderLine>();
    public DbSet<ProductReceipt> ProductReceipts => Set<ProductReceipt>();
    public DbSet<ProductReceiptLine> ProductReceiptLines => Set<ProductReceiptLine>();
    public DbSet<VendorInvoice> VendorInvoices => Set<VendorInvoice>();
    public DbSet<VendorInvoiceLine> VendorInvoiceLines => Set<VendorInvoiceLine>();

    // Sales
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<CustomerInvoice> CustomerInvoices => Set<CustomerInvoice>();
    public DbSet<CustomerInvoiceLine> CustomerInvoiceLines => Set<CustomerInvoiceLine>();

    // Finance
    public DbSet<MainAccount> MainAccounts => Set<MainAccount>();
    public DbSet<GeneralJournal> GeneralJournals => Set<GeneralJournal>();
    public DbSet<GeneralJournalLine> GeneralJournalLines => Set<GeneralJournalLine>();
    public DbSet<LedgerEntry> LedgerEntries => Set<LedgerEntry>();

    // HR
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Position> Positions => Set<Position>();
    public DbSet<Employee> Employees => Set<Employee>();

    // Workflow
    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();
    public DbSet<WorkflowStep> WorkflowSteps => Set<WorkflowStep>();
    public DbSet<WorkflowAssignment> WorkflowAssignments => Set<WorkflowAssignment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasDefaultSchema("System");
        builder.ApplyConfigurationsFromAssembly(typeof(MiniErpDbContext).Assembly);

        // Identity tables in System schema for clarity
        builder.Entity<ApplicationUser>().ToTable("Users");
        builder.Entity<IdentityRole>().ToTable("Roles");
        builder.Entity<IdentityUserRole<string>>().ToTable("UserRoles");
        builder.Entity<IdentityUserClaim<string>>().ToTable("UserClaims");
        builder.Entity<IdentityUserLogin<string>>().ToTable("UserLogins");
        builder.Entity<IdentityRoleClaim<string>>().ToTable("RoleClaims");
        builder.Entity<IdentityUserToken<string>>().ToTable("UserTokens");
    }
}
