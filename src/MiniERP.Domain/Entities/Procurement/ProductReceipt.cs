using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Procurement;

public sealed class ProductReceipt : CompanyEntity, IAggregateRoot
{
    private readonly List<ProductReceiptLine> _lines = new();

    public string ReceiptNumber { get; private set; } = string.Empty;
    public long PurchaseOrderId { get; private set; }
    public long VendorId { get; private set; }
    public DateTime ReceiptDate { get; private set; }
    public long WarehouseId { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<ProductReceiptLine> Lines => _lines.AsReadOnly();

    private ProductReceipt() { }

    public ProductReceipt(long companyId, string dataAreaId, string receiptNumber, long purchaseOrderId, long vendorId, DateTime receiptDate, long warehouseId, string? notes)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(receiptNumber)) throw new ArgumentException("Receipt number is required.", nameof(receiptNumber));
        if (purchaseOrderId <= 0) throw new ArgumentException("Purchase order is required.", nameof(purchaseOrderId));
        if (vendorId <= 0) throw new ArgumentException("Vendor is required.", nameof(vendorId));
        if (warehouseId <= 0) throw new ArgumentException("Warehouse is required.", nameof(warehouseId));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        ReceiptNumber = receiptNumber.Trim().ToUpperInvariant();
        PurchaseOrderId = purchaseOrderId;
        VendorId = vendorId;
        ReceiptDate = receiptDate.Date;
        WarehouseId = warehouseId;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void AddLine(long purchaseOrderLineId, long productId, decimal quantity)
    {
        if (_lines.Any(l => l.PurchaseOrderLineId == purchaseOrderLineId))
            throw new InvalidOperationException("The same purchase order line cannot be received twice in one receipt.");
        _lines.Add(new ProductReceiptLine(CompanyId, DataAreaId, purchaseOrderLineId, productId, quantity));
    }
}
