using System.ComponentModel.DataAnnotations;

namespace MiniERP.Web.ViewModels;

public sealed class ProductReceiptCreateViewModel
{
    public long PurchaseOrderId { get; set; }
    public string PurchaseOrderNumber { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Receipt date")]
    public DateTime ReceiptDate { get; set; } = DateTime.UtcNow.Date;

    [Required]
    [Display(Name = "Warehouse")]
    public long WarehouseId { get; set; }

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<ProductReceiptLineInputModel> Lines { get; set; } = new();
    public IReadOnlyList<SelectOption> WarehouseOptions { get; set; } = Array.Empty<SelectOption>();
}

public sealed class ProductReceiptLineInputModel
{
    public long PurchaseOrderLineId { get; set; }
    public long ProductId { get; set; }
    public string ProductLabel { get; set; } = string.Empty;
    public decimal OrderedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }

    [Range(0, 999999999)]
    [Display(Name = "Receive now")]
    public decimal ReceiveNow { get; set; }
}

public sealed class ProductReceiptListViewModel
{
    public IReadOnlyList<ProductReceiptRowViewModel> Items { get; set; } = Array.Empty<ProductReceiptRowViewModel>();
}

public sealed class ProductReceiptRowViewModel
{
    public long RecId { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string PurchaseOrderNumber { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public DateTime ReceiptDate { get; set; }
    public string WarehouseName { get; set; } = string.Empty;
}
