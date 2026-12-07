using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Procurement;

public sealed class PurchaseOrderLine : CompanyEntity
{
    public long PurchaseOrderId { get; private set; }
    public int LineNumber { get; private set; }
    public long ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineAmount { get; private set; }

    private PurchaseOrderLine() { }

    internal PurchaseOrderLine(long companyId, string dataAreaId, int lineNumber, long productId, decimal quantity, decimal unitPrice)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (lineNumber <= 0) throw new ArgumentOutOfRangeException(nameof(lineNumber));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price cannot be negative.");

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        LineNumber = lineNumber;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineAmount = decimal.Round(quantity * unitPrice, 4, MidpointRounding.AwayFromZero);
    }

    internal void SetPurchaseOrderId(long purchaseOrderId) => PurchaseOrderId = purchaseOrderId;
}
