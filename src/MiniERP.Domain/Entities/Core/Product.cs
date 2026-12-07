using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Core;

/// <summary>
/// Product master (item/service). Company-scoped; product number is unique per company.
/// Inactive products must not be used in new transactions (enforced by application services).
/// </summary>
public sealed class Product : CompanyEntity, IAggregateRoot
{
    public string ProductNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public ProductType ProductType { get; private set; } = ProductType.Item;
    public long? CategoryId { get; private set; }
    public long UnitOfMeasureId { get; private set; }
    public string? DefaultCurrencyCode { get; private set; }
    public decimal? BaseSalesPrice { get; private set; }
    public decimal? BasePurchasePrice { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Product() { }

    public Product(long companyId, string dataAreaId, string productNumber, string name, long unitOfMeasureId, ProductType productType = ProductType.Item)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        ProductType = productType;
        Update(productNumber, name, null, null, unitOfMeasureId, null, null, null, true);
    }

    public void Update(string productNumber, string name, string? description, long? categoryId, long unitOfMeasureId,
        string? defaultCurrencyCode, decimal? baseSalesPrice, decimal? basePurchasePrice, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(productNumber)) throw new ArgumentException("Product number is required.", nameof(productNumber));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Product name is required.", nameof(name));
        if (unitOfMeasureId <= 0) throw new ArgumentException("Unit of measure is required.", nameof(unitOfMeasureId));
        if (baseSalesPrice is < 0) throw new ArgumentOutOfRangeException(nameof(baseSalesPrice), "Sales price cannot be negative.");
        if (basePurchasePrice is < 0) throw new ArgumentOutOfRangeException(nameof(basePurchasePrice), "Purchase price cannot be negative.");

        ProductNumber = productNumber.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        CategoryId = categoryId;
        UnitOfMeasureId = unitOfMeasureId;
        DefaultCurrencyCode = string.IsNullOrWhiteSpace(defaultCurrencyCode) ? null : defaultCurrencyCode.Trim().ToUpperInvariant();
        BaseSalesPrice = baseSalesPrice;
        BasePurchasePrice = basePurchasePrice;
        IsActive = isActive;
    }
}
