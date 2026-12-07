using System.ComponentModel.DataAnnotations;

namespace MiniERP.Web.ViewModels;

public sealed class InventoryOnHandRowViewModel
{
    public string Product { get; set; } = string.Empty;
    public string Warehouse { get; set; } = string.Empty;
    public decimal OnHandQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal AvailableQuantity { get; set; }
}

public sealed class InventoryOnHandListViewModel
{
    public IReadOnlyList<InventoryOnHandRowViewModel> Items { get; set; } = Array.Empty<InventoryOnHandRowViewModel>();
}

public sealed class InventoryTransactionRowViewModel
{
    public DateTime TransactionDate { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Product { get; set; } = string.Empty;
    public string Warehouse { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public string? ReferenceNumber { get; set; }
    public string? Notes { get; set; }
}

public sealed class InventoryTransactionListViewModel
{
    public IReadOnlyList<InventoryTransactionRowViewModel> Items { get; set; } = Array.Empty<InventoryTransactionRowViewModel>();
}

public sealed class InventoryAdjustmentViewModel
{
    [Required]
    [Display(Name = "Product")]
    public long ProductId { get; set; }

    [Required]
    [Display(Name = "Warehouse")]
    public long WarehouseId { get; set; }

    [Range(-999999999, 999999999)]
    [Display(Name = "Quantity delta (+/-)")]
    public decimal DeltaQuantity { get; set; }

    [Required, StringLength(200)]
    public string Reason { get; set; } = string.Empty;

    [StringLength(30)]
    [Display(Name = "Reference number")]
    public string? ReferenceNumber { get; set; }

    public IReadOnlyList<SelectOption> ProductOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> WarehouseOptions { get; set; } = Array.Empty<SelectOption>();
}

public sealed class InventoryTransferViewModel
{
    [Required]
    [Display(Name = "Product")]
    public long ProductId { get; set; }

    [Required]
    [Display(Name = "From warehouse")]
    public long FromWarehouseId { get; set; }

    [Required]
    [Display(Name = "To warehouse")]
    public long ToWarehouseId { get; set; }

    [Range(0.0001, 999999999)]
    public decimal Quantity { get; set; }

    [StringLength(30)]
    [Display(Name = "Reference number")]
    public string? ReferenceNumber { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }

    public IReadOnlyList<SelectOption> ProductOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> WarehouseOptions { get; set; } = Array.Empty<SelectOption>();
}

public sealed class InventoryReservationRowViewModel
{
    public long RecId { get; set; }
    public string Product { get; set; } = string.Empty;
    public string Warehouse { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public string ReferenceType { get; set; } = string.Empty;
    public long ReferenceId { get; set; }
    public string Status { get; set; } = string.Empty;
}

public sealed class InventoryReservationListViewModel
{
    public IReadOnlyList<InventoryReservationRowViewModel> Items { get; set; } = Array.Empty<InventoryReservationRowViewModel>();
}

public sealed class InventoryReserveViewModel
{
    [Required]
    [Display(Name = "Product")]
    public long ProductId { get; set; }

    [Required]
    [Display(Name = "Warehouse")]
    public long WarehouseId { get; set; }

    [Range(0.0001, 999999999)]
    public decimal Quantity { get; set; }

    [Required, StringLength(50)]
    [Display(Name = "Reference type")]
    public string ReferenceType { get; set; } = "Manual";

    [Range(1, long.MaxValue)]
    [Display(Name = "Reference ID")]
    public long ReferenceId { get; set; } = 1;

    public IReadOnlyList<SelectOption> ProductOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> WarehouseOptions { get; set; } = Array.Empty<SelectOption>();
}
