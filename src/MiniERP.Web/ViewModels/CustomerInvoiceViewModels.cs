using MiniERP.Domain.Enums;

namespace MiniERP.Web.ViewModels;

public sealed class CustomerInvoiceListItemViewModel
{
    public long RecId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string SalesOrderNumber { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public CustomerInvoiceStatus Status { get; set; }
}

public sealed class CustomerInvoiceListViewModel
{
    public IReadOnlyList<CustomerInvoiceListItemViewModel> Items { get; set; } = Array.Empty<CustomerInvoiceListItemViewModel>();
}

public sealed class CustomerInvoiceDetailsViewModel
{
    public long RecId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string SalesOrderNumber { get; set; } = string.Empty;
    public long SalesOrderId { get; set; }
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal Balance => TotalAmount - PaidAmount;
    public CustomerInvoiceStatus Status { get; set; }
    public IReadOnlyList<CustomerInvoiceLineRowViewModel> Lines { get; set; } = Array.Empty<CustomerInvoiceLineRowViewModel>();
}

public sealed class CustomerInvoiceLineRowViewModel
{
    public string Product { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal LineAmount { get; set; }
}
