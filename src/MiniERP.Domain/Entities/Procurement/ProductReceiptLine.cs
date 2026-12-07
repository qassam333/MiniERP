using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Procurement;

public sealed class ProductReceiptLine : CompanyEntity
{
    public long ProductReceiptId { get; private set; }
    public long PurchaseOrderLineId { get; private set; }
    public long ProductId { get; private set; }
    public decimal Quantity { get; private set; }

    private ProductReceiptLine() { }

    public ProductReceiptLine(long companyId, string dataAreaId, long purchaseOrderLineId, long productId, decimal quantity)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (purchaseOrderLineId <= 0) throw new ArgumentException("Purchase order line is required.", nameof(purchaseOrderLineId));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        PurchaseOrderLineId = purchaseOrderLineId;
        ProductId = productId;
        Quantity = quantity;
    }
}
