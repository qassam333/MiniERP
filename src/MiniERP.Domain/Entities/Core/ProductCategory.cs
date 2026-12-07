using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Core;

/// <summary>
/// Product category for grouping and reporting. Company-scoped because different legal entities may classify differently.
/// </summary>
public sealed class ProductCategory : CompanyEntity, IAggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    private ProductCategory() { }

    public ProductCategory(long companyId, string dataAreaId, string code, string name, string? description = null)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        Update(code, name, description, true);
    }

    public void Update(string code, string name, string? description, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Category code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Category name is required.", nameof(name));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        IsActive = isActive;
    }
}
