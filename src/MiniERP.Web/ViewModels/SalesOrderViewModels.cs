using System.ComponentModel.DataAnnotations;
using MiniERP.Domain.Enums;

namespace MiniERP.Web.ViewModels;

public sealed class SalesOrderListItemViewModel
{
    public long RecId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public SalesOrderStatus Status { get; set; }
}

public sealed class SalesOrderListViewModel
{
    public IReadOnlyList<SalesOrderListItemViewModel> Items { get; set; } = Array.Empty<SalesOrderListItemViewModel>();
}

public sealed class SalesOrderLineInputModel
{
    public long? RecId { get; set; }
    [Required] public long ProductId { get; set; }
    [Range(0.0001, 999999999)] public decimal Quantity { get; set; }
    [Range(0, 999999999)] public decimal UnitPrice { get; set; }
    [Range(0, 100)] public decimal DiscountPercent { get; set; }
}

public sealed class SalesOrderEditViewModel
{
    public long? RecId { get; set; }
    public string? OrderNumber { get; set; }
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    [Required] [Display(Name = "Customer")] public long CustomerId { get; set; }
    [Required] [DataType(DataType.Date)] [Display(Name = "Order date")] public DateTime OrderDate { get; set; } = DateTime.UtcNow.Date;
    [DataType(DataType.Date)] [Display(Name = "Requested delivery")] public DateTime? RequestedDeliveryDate { get; set; }
    [Required] [StringLength(3)] [Display(Name = "Currency")] public string CurrencyCode { get; set; } = "KWD";
    [Display(Name = "Default warehouse")] public long? DefaultWarehouseId { get; set; }
    [StringLength(500)] public string? Notes { get; set; }

    public List<SalesOrderLineInputModel> Lines { get; set; } = new() { new SalesOrderLineInputModel() };

    public IReadOnlyList<SelectOption> CustomerOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> ProductOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> WarehouseOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<string> CurrencyOptions { get; set; } = Array.Empty<string>();
}

public sealed class SalesOrderDetailsViewModel
{
    public long RecId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public DateTime? RequestedDeliveryDate { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public string? WarehouseName { get; set; }
    public SalesOrderStatus Status { get; set; }
    public string? Notes { get; set; }
    public decimal TotalAmount { get; set; }
    public IReadOnlyList<SalesOrderLineRowViewModel> Lines { get; set; } = Array.Empty<SalesOrderLineRowViewModel>();
    public bool CanEdit { get; set; }
    public bool CanSubmit { get; set; }
    public bool CanApprove { get; set; }
    public bool CanReserve { get; set; }
    public bool CanShip { get; set; }
    public bool CanInvoice { get; set; }
    public bool CanCancel { get; set; }
}

public sealed class SalesOrderLineRowViewModel
{
    public long RecId { get; set; }
    public int LineNumber { get; set; }
    public string Product { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal LineAmount { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal ShippedQuantity { get; set; }
    public decimal InvoicedQuantity { get; set; }
    public decimal RemainingQuantity { get; set; }
}

public sealed class SalesShipmentInputModel
{
    public long SalesOrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public DateTime ShipmentDate { get; set; } = DateTime.UtcNow.Date;
    public List<SalesShipmentLineInputModel> Lines { get; set; } = new();
}

public sealed class SalesShipmentLineInputModel
{
    public long SalesOrderLineId { get; set; }
    public long ProductId { get; set; }
    public string Product { get; set; } = string.Empty;
    public decimal OrderedQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal ShippedQuantity { get; set; }
    [Range(0, 999999999)] public decimal ShipNow { get; set; }
    public long? ReservationId { get; set; }
}
