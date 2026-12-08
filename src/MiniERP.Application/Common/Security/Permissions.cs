namespace MiniERP.Application.Common.Security;

/// <summary>
/// Well-known role names seeded by the application.
/// </summary>
public static class AppRoles
{
    public const string Administrator = "Administrator";
    public const string PurchasingManager = "PurchasingManager";
    public const string Warehouse = "Warehouse";
    public const string Sales = "Sales";
    public const string Finance = "Finance";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Administrator, PurchasingManager, Warehouse, Sales, Finance
    };
}

/// <summary>
/// Permission claim values used by authorization policies. Roles receive these claims
/// through the role management UI; the Administrator role implicitly holds every permission.
/// </summary>
public static class Permissions
{
    public const string ClaimType = "permission";

    public const string UsersManage = "system.users.manage";
    public const string RolesManage = "system.roles.manage";
    public const string CompaniesManage = "system.companies.manage";
    public const string NumberSequencesManage = "system.numbersequences.manage";
    public const string CurrenciesManage = "system.currencies.manage";
    public const string SettingsManage = "system.settings.manage";
    public const string AuditLogsView = "system.auditlogs.view";

    // Master data
    public const string UnitsManage = "core.units.manage";
    public const string ProductCategoriesManage = "core.productcategories.manage";
    public const string ProductsManage = "core.products.manage";
    public const string CustomersManage = "core.customers.manage";
    public const string VendorsManage = "core.vendors.manage";
    public const string WarehousesManage = "inventory.warehouses.manage";
    public const string LocationsManage = "inventory.locations.manage";

    // Procurement
    public const string PurchaseOrdersRead = "procurement.purchaseorders.read";
    public const string PurchaseOrdersManage = "procurement.purchaseorders.manage";
    public const string PurchaseOrdersApprove = "procurement.purchaseorders.approve";
    public const string ProductReceiptsRead = "procurement.productreceipts.read";
    public const string ProductReceiptsManage = "procurement.productreceipts.manage";
    public const string VendorInvoicesRead = "procurement.vendorinvoices.read";
    public const string VendorInvoicesManage = "procurement.vendorinvoices.manage";

    // Inventory
    public const string InventoryOnHandView = "inventory.onhand.view";
    public const string InventoryTransactionsView = "inventory.transactions.view";
    public const string InventoryAdjustmentsManage = "inventory.adjustments.manage";
    public const string InventoryTransfersManage = "inventory.transfers.manage";
    public const string InventoryReservationsManage = "inventory.reservations.manage";

    // Sales
    public const string SalesOrdersRead = "sales.salesorders.read";
    public const string SalesOrdersManage = "sales.salesorders.manage";
    public const string SalesOrdersApprove = "sales.salesorders.approve";
    public const string CustomerInvoicesRead = "sales.customerinvoices.read";
    public const string CustomerInvoicesManage = "sales.customerinvoices.manage";

    // Finance
    public const string ChartOfAccountsManage = "finance.accounts.manage";
    public const string GeneralJournalsRead = "finance.journals.read";
    public const string GeneralJournalsManage = "finance.journals.manage";
    public const string GeneralJournalsPost = "finance.journals.post";
    public const string LedgerView = "finance.ledger.view";

    // HR / Workflow
    public const string HrManage = "hr.manage";
    public const string WorkflowManage = "workflow.manage";
    public const string WorkflowApprove = "workflow.approve";

    // Reporting
    public const string ReportsView = "reports.view";

    public static readonly IReadOnlyList<PermissionDescriptor> All = new[]
    {
        new PermissionDescriptor(UsersManage, "Manage users"),
        new PermissionDescriptor(RolesManage, "Manage roles and permissions"),
        new PermissionDescriptor(CompaniesManage, "Manage companies"),
        new PermissionDescriptor(NumberSequencesManage, "Manage number sequences"),
        new PermissionDescriptor(CurrenciesManage, "Manage currencies"),
        new PermissionDescriptor(SettingsManage, "Manage application settings"),
        new PermissionDescriptor(AuditLogsView, "View audit log"),

        new PermissionDescriptor(UnitsManage, "Manage units of measure"),
        new PermissionDescriptor(ProductCategoriesManage, "Manage product categories"),
        new PermissionDescriptor(ProductsManage, "Manage products"),
        new PermissionDescriptor(CustomersManage, "Manage customers"),
        new PermissionDescriptor(VendorsManage, "Manage vendors"),
        new PermissionDescriptor(WarehousesManage, "Manage warehouses"),
        new PermissionDescriptor(LocationsManage, "Manage warehouse locations"),

        new PermissionDescriptor(PurchaseOrdersRead, "View purchase orders"),
        new PermissionDescriptor(PurchaseOrdersManage, "Create and edit purchase orders"),
        new PermissionDescriptor(PurchaseOrdersApprove, "Approve/confirm purchase orders"),
        new PermissionDescriptor(ProductReceiptsRead, "View product receipts"),
        new PermissionDescriptor(ProductReceiptsManage, "Post product receipts"),
        new PermissionDescriptor(VendorInvoicesRead, "View vendor invoices"),
        new PermissionDescriptor(VendorInvoicesManage, "Post vendor invoices"),

        new PermissionDescriptor(InventoryOnHandView, "View inventory on-hand"),
        new PermissionDescriptor(InventoryTransactionsView, "View inventory transactions"),
        new PermissionDescriptor(InventoryAdjustmentsManage, "Post inventory adjustments"),
        new PermissionDescriptor(InventoryTransfersManage, "Post inventory transfers"),
        new PermissionDescriptor(InventoryReservationsManage, "Manage inventory reservations"),

        new PermissionDescriptor(SalesOrdersRead, "View sales orders"),
        new PermissionDescriptor(SalesOrdersManage, "Create and edit sales orders"),
        new PermissionDescriptor(SalesOrdersApprove, "Approve sales orders"),
        new PermissionDescriptor(CustomerInvoicesRead, "View customer invoices"),
        new PermissionDescriptor(CustomerInvoicesManage, "Post customer invoices and payments"),

        new PermissionDescriptor(ChartOfAccountsManage, "Manage chart of accounts"),
        new PermissionDescriptor(GeneralJournalsRead, "View general journals"),
        new PermissionDescriptor(GeneralJournalsManage, "Create and edit general journals"),
        new PermissionDescriptor(GeneralJournalsPost, "Post general journals"),
        new PermissionDescriptor(LedgerView, "View ledger entries and trial balance"),

        new PermissionDescriptor(HrManage, "Manage departments, positions, and employees"),
        new PermissionDescriptor(WorkflowManage, "Manage workflow definitions"),
        new PermissionDescriptor(WorkflowApprove, "Approve or reject workflow assignments"),

        new PermissionDescriptor(ReportsView, "View dashboards and reports")
    };

    public static string GetPolicyName(string permission) => "Permission:" + permission;
}

public sealed record PermissionDescriptor(string Value, string DisplayName);


