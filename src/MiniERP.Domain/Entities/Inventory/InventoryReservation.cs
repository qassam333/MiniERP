using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Inventory;

public sealed class InventoryReservation : CompanyEntity
{
    public long ProductId { get; private set; }
    public long WarehouseId { get; private set; }
    public decimal Quantity { get; private set; }
    public string ReferenceType { get; private set; } = string.Empty;
    public long ReferenceId { get; private set; }
    public int? ReferenceLineNumber { get; private set; }
    public InventoryReservationStatus Status { get; private set; } = InventoryReservationStatus.Active;

    private InventoryReservation() { }

    public InventoryReservation(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long referenceId, int? referenceLineNumber)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (warehouseId <= 0) throw new ArgumentException("Warehouse is required.", nameof(warehouseId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (string.IsNullOrWhiteSpace(referenceType)) throw new ArgumentException("Reference type is required.", nameof(referenceType));
        if (referenceId <= 0) throw new ArgumentException("Reference is required.", nameof(referenceId));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        ProductId = productId;
        WarehouseId = warehouseId;
        Quantity = quantity;
        ReferenceType = referenceType.Trim();
        ReferenceId = referenceId;
        ReferenceLineNumber = referenceLineNumber;
        Status = InventoryReservationStatus.Active;
    }

    public void Release()
    {
        if (Status != InventoryReservationStatus.Active) throw new InvalidOperationException("Only active reservations can be released.");
        Status = InventoryReservationStatus.Released;
    }

    public void Consume(decimal quantity)
    {
        if (Status != InventoryReservationStatus.Active) throw new InvalidOperationException("Only active reservations can be consumed.");
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (quantity > Quantity) throw new InvalidOperationException("Cannot consume more than reserved quantity.");
        Quantity -= quantity;
        if (Quantity == 0m)
            Status = InventoryReservationStatus.Consumed;
    }

    public void Consume() => Consume(Quantity);
}
