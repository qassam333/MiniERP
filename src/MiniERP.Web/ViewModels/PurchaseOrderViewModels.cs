using System.ComponentModel.DataAnnotations;
using MiniERP.Domain.Enums;

namespace MiniERP.Web.ViewModels;

public sealed class PurchaseOrderListViewModel
{
    public IReadOnlyList<PurchaseOrderRowViewModel> Items { get; set; } = Array.Empty<PurchaseOrderRowViewModel>();
}

public sealed class PurchaseOrderRowViewModel
{
    public long RecId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public PurchaseOrderStatus Status { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
}

public sealed class PurchaseOrderLineEditModel
{
    [Required]
    [Display(Name = "Product")]
    public long ProductId { get; set; }

    [Range(0.0001, 999999999)]
    public decimal Quantity { get; set; } = 1;

    [Range(0, 999999999)]
    [Display(Name = "Unit price")]
    public decimal UnitPrice { get; set; }
}

public sealed class PurchaseOrderEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    public string? OrderNumber { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public bool CanEdit => IsNew || Status == PurchaseOrderStatus.Draft;

    [Required]
    [Display(Name = "Vendor")]
    public long VendorId { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Order date")]
    public DateTime OrderDate { get; set; } = DateTime.UtcNow.Date;

    [DataType(DataType.Date)]
    [Display(Name = "Requested delivery date")]
    public DateTime? RequestedDeliveryDate { get; set; }

    [Required, StringLength(3, MinimumLength = 3)]
    [Display(Name = "Currency")]
    public string CurrencyCode { get; set; } = "KWD";

    [StringLength(1000)]
    public string? Notes { get; set; }

    public List<PurchaseOrderLineEditModel> Lines { get; set; } = new() { new PurchaseOrderLineEditModel() };

    public IReadOnlyList<SelectOption> VendorOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<ProductOption> ProductOptions { get; set; } = Array.Empty<ProductOption>();
}

public sealed record ProductOption(long Id, string Label, decimal? PurchasePrice, string? CurrencyCode);
