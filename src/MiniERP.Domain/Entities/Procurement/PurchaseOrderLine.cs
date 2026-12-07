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
    public decimal ReceivedQuantity { get; private set; }
    public decimal InvoicedQuantity { get; private set; }

    private PurchaseOrderLine() { }

    public PurchaseOrderLine(long companyId, string dataAreaId, int lineNumber, long productId, decimal quantity, decimal unitPrice)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (lineNumber <= 0) throw new ArgumentException("Line number must be positive.", nameof(lineNumber));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        LineNumber = lineNumber;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        LineAmount = decimal.Round(quantity * unitPrice, 2, MidpointRounding.AwayFromZero);
        ReceivedQuantity = 0m;
        InvoicedQuantity = 0m;
    }

    public void ApplyReceipt(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Receipt quantity must be greater than zero.", nameof(quantity));
        if (ReceivedQuantity + quantity > Quantity)
            throw new InvalidOperationException("Cannot receive more than the ordered quantity.");
        ReceivedQuantity += quantity;
    }

    public void ApplyInvoice(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Invoice quantity must be greater than zero.", nameof(quantity));
        if (InvoicedQuantity + quantity > ReceivedQuantity)
            throw new InvalidOperationException("Cannot invoice more than the received quantity.");
        InvoicedQuantity += quantity;
    }

    public decimal RemainingQuantity => Quantity - ReceivedQuantity;
    public decimal RemainingToInvoiceQuantity => ReceivedQuantity - InvoicedQuantity;
}
