using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Inventory;

public sealed class InventoryTransaction : CompanyEntity
{
    public DateTime TransactionDate { get; private set; }
    public InventoryTransactionType TransactionType { get; private set; }
    public long ProductId { get; private set; }
    public long WarehouseId { get; private set; }
    public long? LocationId { get; private set; }
    public decimal Quantity { get; private set; } // positive for in, negative for out
    public string ReferenceType { get; private set; } = string.Empty;
    public long? ReferenceId { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public string? Notes { get; private set; }

    private InventoryTransaction() { }

    public InventoryTransaction(long companyId, string dataAreaId, DateTime transactionDate, InventoryTransactionType transactionType,
        long productId, long warehouseId, long? locationId, decimal quantity, string referenceType, long? referenceId, string? referenceNumber, string? notes)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (warehouseId <= 0) throw new ArgumentException("Warehouse is required.", nameof(warehouseId));
        if (quantity == 0) throw new ArgumentException("Quantity cannot be zero.", nameof(quantity));
        if (string.IsNullOrWhiteSpace(referenceType)) throw new ArgumentException("Reference type is required.", nameof(referenceType));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        TransactionDate = transactionDate;
        TransactionType = transactionType;
        ProductId = productId;
        WarehouseId = warehouseId;
        LocationId = locationId;
        Quantity = quantity;
        ReferenceType = referenceType.Trim();
        ReferenceId = referenceId;
        ReferenceNumber = string.IsNullOrWhiteSpace(referenceNumber) ? null : referenceNumber.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }
}
