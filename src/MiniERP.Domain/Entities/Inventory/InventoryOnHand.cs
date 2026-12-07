using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Inventory;

public sealed class InventoryOnHand : CompanyEntity
{
    public long ProductId { get; private set; }
    public long WarehouseId { get; private set; }
    public long? LocationId { get; private set; }
    public decimal OnHandQuantity { get; private set; }
    public decimal ReservedQuantity { get; private set; }

    public decimal AvailableQuantity => OnHandQuantity - ReservedQuantity;

    private InventoryOnHand() { }

    public InventoryOnHand(long companyId, string dataAreaId, long productId, long warehouseId, long? locationId)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (warehouseId <= 0) throw new ArgumentException("Warehouse is required.", nameof(warehouseId));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        ProductId = productId;
        WarehouseId = warehouseId;
        LocationId = locationId;
        OnHandQuantity = 0m;
        ReservedQuantity = 0m;
    }

    public void ApplyQuantityDelta(decimal delta)
    {
        var newOnHand = OnHandQuantity + delta;
        if (newOnHand < 0) throw new InvalidOperationException("On-hand quantity cannot become negative.");
        if (newOnHand < ReservedQuantity) throw new InvalidOperationException("On-hand quantity cannot fall below reserved quantity.");
        OnHandQuantity = newOnHand;
    }

    public void Reserve(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Reservation quantity must be greater than zero.", nameof(quantity));
        if (ReservedQuantity + quantity > OnHandQuantity)
            throw new InvalidOperationException("Cannot reserve more than available on-hand quantity.");
        ReservedQuantity += quantity;
    }

    public void ReleaseReservation(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (quantity > ReservedQuantity) throw new InvalidOperationException("Cannot release more than reserved quantity.");
        ReservedQuantity -= quantity;
    }

    public void ConsumeReservation(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (quantity > ReservedQuantity) throw new InvalidOperationException("Cannot consume more than reserved quantity.");
        if (quantity > OnHandQuantity) throw new InvalidOperationException("Cannot consume more than on-hand quantity.");
        ReservedQuantity -= quantity;
        OnHandQuantity -= quantity;
    }
}
