using System.ComponentModel.DataAnnotations;
using MiniERP.Domain.Enums;

namespace MiniERP.Web.ViewModels;

public sealed class UnitListViewModel { public IReadOnlyList<UnitRowViewModel> Items { get; set; } = Array.Empty<UnitRowViewModel>(); }
public sealed class UnitRowViewModel
{
    public long RecId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
public sealed class UnitEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, StringLength(20)] public string Code { get; set; } = string.Empty;
    [Required, StringLength(100)] public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class ProductCategoryListViewModel { public IReadOnlyList<ProductCategoryRowViewModel> Items { get; set; } = Array.Empty<ProductCategoryRowViewModel>(); }
public sealed class ProductCategoryRowViewModel
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
public sealed class ProductCategoryEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, StringLength(30)] public string Code { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
    [StringLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ProductListViewModel { public IReadOnlyList<ProductRowViewModel> Items { get; set; } = Array.Empty<ProductRowViewModel>(); }
public sealed class ProductRowViewModel
{
    public long RecId { get; set; }
    public string ProductNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ProductType { get; set; } = string.Empty;
    public string? CategoryName { get; set; }
    public string UnitCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
public sealed class ProductEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, StringLength(50), Display(Name = "Product number")] public string ProductNumber { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
    [StringLength(1000)] public string? Description { get; set; }
    [Display(Name = "Product type")] public ProductType ProductType { get; set; } = ProductType.Item;
    [Display(Name = "Category")] public long? CategoryId { get; set; }
    [Required, Display(Name = "Unit of measure")] public long UnitOfMeasureId { get; set; }
    [StringLength(3, MinimumLength = 3), Display(Name = "Currency")] public string? DefaultCurrencyCode { get; set; }
    [Range(0, 999999999), Display(Name = "Base sales price")] public decimal? BaseSalesPrice { get; set; }
    [Range(0, 999999999), Display(Name = "Base purchase price")] public decimal? BasePurchasePrice { get; set; }
    public bool IsActive { get; set; } = true;

    public IReadOnlyList<SelectOption> CategoryOptions { get; set; } = Array.Empty<SelectOption>();
    public IReadOnlyList<SelectOption> UnitOptions { get; set; } = Array.Empty<SelectOption>();
}
public sealed record SelectOption(long Id, string Label);

public sealed class CustomerListViewModel { public IReadOnlyList<CustomerRowViewModel> Items { get; set; } = Array.Empty<CustomerRowViewModel>(); }
public sealed class CustomerRowViewModel
{
    public long RecId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
}
public sealed class CustomerEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, StringLength(30), Display(Name = "Account number")] public string AccountNumber { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
    [StringLength(200), Display(Name = "Contact name")] public string? ContactName { get; set; }
    [EmailAddress, StringLength(256)] public string? Email { get; set; }
    [StringLength(50)] public string? Phone { get; set; }
    [StringLength(3, MinimumLength = 3), Display(Name = "Currency")] public string? CurrencyCode { get; set; }
    [Range(0, 3650), Display(Name = "Payment terms (days)")] public int PaymentTermsDays { get; set; }
    [Range(0, 999999999), Display(Name = "Credit limit")] public decimal CreditLimit { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class VendorListViewModel { public IReadOnlyList<VendorRowViewModel> Items { get; set; } = Array.Empty<VendorRowViewModel>(); }
public sealed class VendorRowViewModel
{
    public long RecId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; }
}
public sealed class VendorEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, StringLength(30), Display(Name = "Account number")] public string AccountNumber { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
    [StringLength(200), Display(Name = "Contact name")] public string? ContactName { get; set; }
    [EmailAddress, StringLength(256)] public string? Email { get; set; }
    [StringLength(50)] public string? Phone { get; set; }
    [StringLength(3, MinimumLength = 3), Display(Name = "Currency")] public string? CurrencyCode { get; set; }
    [Range(0, 3650), Display(Name = "Payment terms (days)")] public int PaymentTermsDays { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class WarehouseListViewModel { public IReadOnlyList<WarehouseRowViewModel> Items { get; set; } = Array.Empty<WarehouseRowViewModel>(); }
public sealed class WarehouseRowViewModel
{
    public long RecId { get; set; }
    public string WarehouseCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
public sealed class WarehouseEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, StringLength(20), Display(Name = "Warehouse code")] public string WarehouseCode { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}

public sealed class LocationListViewModel
{
    public long? WarehouseId { get; set; }
    public string? WarehouseName { get; set; }
    public IReadOnlyList<LocationRowViewModel> Items { get; set; } = Array.Empty<LocationRowViewModel>();
    public IReadOnlyList<SelectOption> Warehouses { get; set; } = Array.Empty<SelectOption>();
}
public sealed class LocationRowViewModel
{
    public long RecId { get; set; }
    public string WarehouseCode { get; set; } = string.Empty;
    public string LocationCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
public sealed class LocationEditViewModel
{
    public long? RecId { get; set; }
    public bool IsNew => !RecId.HasValue;
    [Required, Display(Name = "Warehouse")] public long WarehouseId { get; set; }
    [Required, StringLength(30), Display(Name = "Location code")] public string LocationCode { get; set; } = string.Empty;
    [Required, StringLength(200)] public string Name { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public IReadOnlyList<SelectOption> Warehouses { get; set; } = Array.Empty<SelectOption>();
}
