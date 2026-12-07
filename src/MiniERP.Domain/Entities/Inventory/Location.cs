using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Inventory;

/// <summary>
/// Storage location within a warehouse. Company-scoped.
/// </summary>
public sealed class Location : CompanyEntity
{
    public long WarehouseId { get; private set; }
    public string LocationCode { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    private Location() { }

    public Location(long companyId, string dataAreaId, long warehouseId, string locationCode, string name)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (warehouseId <= 0) throw new ArgumentException("WarehouseId is required.", nameof(warehouseId));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        WarehouseId = warehouseId;
        Update(locationCode, name, true);
    }

    public void Update(string locationCode, string name, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(locationCode)) throw new ArgumentException("Location code is required.", nameof(locationCode));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Location name is required.", nameof(name));

        LocationCode = locationCode.Trim().ToUpperInvariant();
        Name = name.Trim();
        IsActive = isActive;
    }
}
