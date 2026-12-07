using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Procurement;

public sealed class VendorInvoiceLine : CompanyEntity
{
    public long VendorInvoiceId { get; private set; }
    public long PurchaseOrderLineId { get; private set; }
    public long ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal LineAmount { get; private set; }

    private VendorInvoiceLine() { }

    public VendorInvoiceLine(long companyId, string dataAreaId, long purchaseOrderLineId, long productId, decimal quantity, decimal unitPrice)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (purchaseOrderLineId <= 0) throw new ArgumentException("Purchase order line is required.", nameof(purchaseOrderLineId));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        PurchaseOrderLineId = purchaseOrderLineId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineAmount = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
    }
}
