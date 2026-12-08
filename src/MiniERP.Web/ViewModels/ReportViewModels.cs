namespace MiniERP.Web.ViewModels;

public sealed class StatusCountRowViewModel
{
    public string Status { get; init; } = string.Empty;
    public int Count { get; init; }
    public decimal Amount { get; init; }
}

public sealed class RecentDocumentRowViewModel
{
    public string Type { get; init; } = string.Empty;
    public string Number { get; init; } = string.Empty;
    public string Counterparty { get; init; } = string.Empty;
    public DateTime Date { get; init; }
    public decimal Amount { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class ReportsDashboardViewModel
{
    public decimal InventoryValue { get; init; }
    public decimal OpenPayables { get; init; }
    public decimal OpenReceivables { get; init; }
    public decimal LedgerDebit { get; init; }
    public decimal LedgerCredit { get; init; }
    public int OpenPurchaseOrders { get; init; }
    public int OpenSalesOrders { get; init; }
    public int PendingWorkflows { get; init; }
    public int ActiveEmployees { get; init; }
    public int ActiveProducts { get; init; }
    public int OpenVendorInvoices { get; init; }
    public int OpenCustomerInvoices { get; init; }
    public IReadOnlyList<StatusCountRowViewModel> PurchaseOrderStatuses { get; init; } = [];
    public IReadOnlyList<StatusCountRowViewModel> SalesOrderStatuses { get; init; } = [];
    public IReadOnlyList<RecentDocumentRowViewModel> RecentDocuments { get; init; } = [];
}

public sealed class InventoryValuationRowViewModel
{
    public string ProductNumber { get; init; } = string.Empty;
    public string ProductName { get; init; } = string.Empty;
    public string Warehouse { get; init; } = string.Empty;
    public string Location { get; init; } = string.Empty;
    public decimal OnHand { get; init; }
    public decimal Reserved { get; init; }
    public decimal Available { get; init; }
    public decimal UnitCost { get; init; }
    public decimal Value { get; init; }
}

public sealed class SalesSummaryRowViewModel
{
    public string InvoiceNumber { get; init; } = string.Empty;
    public string Customer { get; init; } = string.Empty;
    public DateTime InvoiceDate { get; init; }
    public DateTime DueDate { get; init; }
    public decimal Total { get; init; }
    public decimal Paid { get; init; }
    public decimal Open { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class PurchasingSummaryRowViewModel
{
    public string InvoiceNumber { get; init; } = string.Empty;
    public string Vendor { get; init; } = string.Empty;
    public string PurchaseOrder { get; init; } = string.Empty;
    public DateTime InvoiceDate { get; init; }
    public decimal Total { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class FinanceSummaryViewModel
{
    public IReadOnlyList<MiniERP.Web.ViewModels.TrialBalanceRowViewModel> TrialBalance { get; init; } = [];
    public IReadOnlyList<LedgerEntryRowViewModel> RecentEntries { get; init; } = [];
    public decimal TotalDebit => TrialBalance.Sum(x => x.Debit);
    public decimal TotalCredit => TrialBalance.Sum(x => x.Credit);
}
