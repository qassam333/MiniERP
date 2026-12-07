using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Inventory;

/// <summary>
/// Warehouse / site. Company-scoped; code is unique per company.
/// </summary>
public sealed class Warehouse : CompanyEntity, IAggregateRoot
{
    public string WarehouseCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    private Warehouse() { }

    public Warehouse(long companyId, string dataAreaId, string warehouseCode, string name)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        Update(warehouseCode, name, true);
    }

    public void Update(string warehouseCode, string name, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(warehouseCode)) throw new ArgumentException("Warehouse code is required.", nameof(warehouseCode));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Warehouse name is required.", nameof(name));

        WarehouseCode = warehouseCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        IsActive = isActive;
    }
}
