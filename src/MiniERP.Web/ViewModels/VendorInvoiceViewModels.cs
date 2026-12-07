using System.ComponentModel.DataAnnotations;

namespace MiniERP.Web.ViewModels;

public sealed class VendorInvoiceCreateViewModel
{
    public long PurchaseOrderId { get; set; }
    public string PurchaseOrderNumber { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string CurrencyCode { get; set; } = "KWD";

    [Required, StringLength(50)]
    [Display(Name = "Vendor invoice number")]
    public string VendorInvoiceNumber { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Invoice date")]
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow.Date;

    [DataType(DataType.Date)]
    [Display(Name = "Due date")]
    public DateTime? DueDate { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<VendorInvoiceLineInputModel> Lines { get; set; } = new();
}

public sealed class VendorInvoiceLineInputModel
{
    public long PurchaseOrderLineId { get; set; }
    public long ProductId { get; set; }
    public string ProductLabel { get; set; } = string.Empty;
    public decimal OrderedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal InvoicedQuantity { get; set; }
    public decimal RemainingToInvoiceQuantity { get; set; }
    public decimal UnitPrice { get; set; }

    [Range(0, 999999999)]
    [Display(Name = "Invoice now")]
    public decimal InvoiceNow { get; set; }
}

public sealed class VendorInvoiceListViewModel
{
    public IReadOnlyList<VendorInvoiceRowViewModel> Items { get; set; } = Array.Empty<VendorInvoiceRowViewModel>();
}

public sealed class VendorInvoiceRowViewModel
{
    public long RecId { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public string VendorInvoiceNumber { get; set; } = string.Empty;
    public string PurchaseOrderNumber { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public DateTime InvoiceDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
}
