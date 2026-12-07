using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Sales;

public sealed class SalesOrderLine : CompanyEntity
{
    public long SalesOrderId { get; private set; }
    public int LineNumber { get; private set; }
    public long ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal LineAmount { get; private set; }
    public decimal ReservedQuantity { get; private set; }
    public decimal ShippedQuantity { get; private set; }
    public decimal InvoicedQuantity { get; private set; }
    public long? InventoryReservationId { get; private set; }

    public decimal RemainingQuantity => Quantity - ShippedQuantity;
    public decimal RemainingToInvoiceQuantity => ShippedQuantity - InvoicedQuantity;

    private SalesOrderLine() { }

    internal SalesOrderLine(long companyId, string dataAreaId, int lineNumber, long productId, decimal quantity, decimal unitPrice, decimal discountPercent)
    {
        if (lineNumber <= 0) throw new ArgumentException("Line number must be positive.", nameof(lineNumber));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));
        if (discountPercent < 0 || discountPercent > 100) throw new ArgumentException("Discount percent must be between 0 and 100.", nameof(discountPercent));

        CompanyId = companyId;
        DataAreaId = dataAreaId;
        LineNumber = lineNumber;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        Recalculate();
    }

    internal void ApplyReservation(decimal quantity, long reservationId)
    {
        if (reservationId <= 0) throw new ArgumentException("Reservation is required.", nameof(reservationId));
        if (quantity <= 0) throw new ArgumentException("Reserved quantity must be greater than zero.", nameof(quantity));
        if (ReservedQuantity + quantity > Quantity) throw new InvalidOperationException("Cannot reserve more than ordered quantity.");
        ReservedQuantity += quantity;
        InventoryReservationId = reservationId;
    }

    internal void ApplyShipment(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Shipped quantity must be greater than zero.", nameof(quantity));
        if (ReservedQuantity < ShippedQuantity + quantity) throw new InvalidOperationException("Cannot ship more than reserved quantity.");
        if (ShippedQuantity + quantity > Quantity) throw new InvalidOperationException("Cannot ship more than ordered quantity.");
        ShippedQuantity += quantity;
    }

    internal void ApplyInvoice(decimal quantity)
    {
        if (quantity <= 0) throw new ArgumentException("Invoiced quantity must be greater than zero.", nameof(quantity));
        if (InvoicedQuantity + quantity > ShippedQuantity) throw new InvalidOperationException("Cannot invoice more than shipped quantity.");
        InvoicedQuantity += quantity;
    }

    private void Recalculate()
    {
        var gross = Quantity * UnitPrice;
        var discount = gross * (DiscountPercent / 100m);
        LineAmount = decimal.Round(gross - discount, 2, MidpointRounding.AwayFromZero);
    }
}
