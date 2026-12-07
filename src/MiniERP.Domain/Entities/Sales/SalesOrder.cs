using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Sales;

public sealed class SalesOrder : CompanyEntity, IAggregateRoot
{
    private readonly List<SalesOrderLine> _lines = new();

    public string OrderNumber { get; private set; } = string.Empty;
    public long CustomerId { get; private set; }
    public DateTime OrderDate { get; private set; }
    public DateTime? RequestedDeliveryDate { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public SalesOrderStatus Status { get; private set; } = SalesOrderStatus.Draft;
    public string? Notes { get; private set; }
    public decimal TotalAmount { get; private set; }
    public long? DefaultWarehouseId { get; private set; }

    public IReadOnlyCollection<SalesOrderLine> Lines => _lines.AsReadOnly();

    private SalesOrder() { }

    public SalesOrder(long companyId, string dataAreaId, string orderNumber, long customerId, DateTime orderDate, string currencyCode, long? defaultWarehouseId)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("Order number is required.", nameof(orderNumber));
        if (customerId <= 0) throw new ArgumentException("Customer is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency is required.", nameof(currencyCode));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        CustomerId = customerId;
        OrderDate = orderDate.Date;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        DefaultWarehouseId = defaultWarehouseId;
        Status = SalesOrderStatus.Draft;
    }

    public void UpdateHeader(long customerId, DateTime orderDate, DateTime? requestedDeliveryDate, string currencyCode, long? defaultWarehouseId, string? notes)
    {
        EnsureDraft();
        if (customerId <= 0) throw new ArgumentException("Customer is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency is required.", nameof(currencyCode));
        CustomerId = customerId;
        OrderDate = orderDate.Date;
        RequestedDeliveryDate = requestedDeliveryDate?.Date;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        DefaultWarehouseId = defaultWarehouseId;
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void ReplaceLines(IEnumerable<(long ProductId, decimal Quantity, decimal UnitPrice, decimal DiscountPercent)> lines)
    {
        EnsureDraft();
        _lines.Clear();
        var lineNumber = 1;
        foreach (var line in lines)
        {
            _lines.Add(new SalesOrderLine(CompanyId, DataAreaId, lineNumber++, line.ProductId, line.Quantity, line.UnitPrice, line.DiscountPercent));
        }
        RecalculateTotal();
    }

    public void Submit(decimal customerCreditLimit)
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("Cannot submit a sales order without lines.");
        if (customerCreditLimit > 0 && TotalAmount > customerCreditLimit)
            throw new InvalidOperationException("Order total exceeds customer credit limit.");
        Status = SalesOrderStatus.Submitted;
    }

    public void Approve()
    {
        if (Status != SalesOrderStatus.Submitted) throw new InvalidOperationException("Only submitted sales orders can be approved.");
        Status = SalesOrderStatus.Approved;
    }

    public void Reject()
    {
        if (Status != SalesOrderStatus.Submitted) throw new InvalidOperationException("Only submitted sales orders can be rejected.");
        Status = SalesOrderStatus.Rejected;
    }

    public void MarkReserved()
    {
        if (Status != SalesOrderStatus.Approved) throw new InvalidOperationException("Only approved sales orders can be reserved.");
        if (_lines.Any(l => l.ReservedQuantity < l.Quantity)) throw new InvalidOperationException("All lines must be fully reserved before marking the order as reserved.");
        Status = SalesOrderStatus.Reserved;
    }

    public void ApplyReservation(long lineId, decimal quantity, long reservationId)
    {
        if (Status is not (SalesOrderStatus.Approved or SalesOrderStatus.Reserved))
            throw new InvalidOperationException("Only approved sales orders can be reserved.");
        var line = _lines.FirstOrDefault(l => l.RecId == lineId) ?? throw new InvalidOperationException("Sales order line was not found.");
        line.ApplyReservation(quantity, reservationId);
        if (Status == SalesOrderStatus.Approved && _lines.All(l => l.ReservedQuantity >= l.Quantity))
            Status = SalesOrderStatus.Reserved;
    }

    public void ApplyShipment(long lineId, decimal quantity)
    {
        if (Status is not (SalesOrderStatus.Reserved or SalesOrderStatus.PartiallyShipped))
            throw new InvalidOperationException("Only reserved sales orders can be shipped.");
        var line = _lines.FirstOrDefault(l => l.RecId == lineId) ?? throw new InvalidOperationException("Sales order line was not found.");
        line.ApplyShipment(quantity);
        Status = _lines.All(l => l.RemainingQuantity == 0m) ? SalesOrderStatus.Shipped : SalesOrderStatus.PartiallyShipped;
    }

    public void ApplyInvoice(long lineId, decimal quantity)
    {
        if (Status is not (SalesOrderStatus.Shipped or SalesOrderStatus.PartiallyShipped or SalesOrderStatus.Invoiced))
            throw new InvalidOperationException("Only shipped sales orders can be invoiced.");
        var line = _lines.FirstOrDefault(l => l.RecId == lineId) ?? throw new InvalidOperationException("Sales order line was not found.");
        line.ApplyInvoice(quantity);
        if (_lines.All(l => l.RemainingQuantity == 0m) && _lines.All(l => l.RemainingToInvoiceQuantity == 0m))
            Status = SalesOrderStatus.Invoiced;
    }

    public void Cancel()
    {
        if (Status is SalesOrderStatus.PartiallyShipped or SalesOrderStatus.Shipped or SalesOrderStatus.Invoiced or SalesOrderStatus.Cancelled)
            throw new InvalidOperationException("Shipped, invoiced, or already cancelled sales orders cannot be cancelled.");
        Status = SalesOrderStatus.Cancelled;
    }

    public void RecalculateTotal() => TotalAmount = _lines.Sum(x => x.LineAmount);

    private void EnsureDraft()
    {
        if (Status != SalesOrderStatus.Draft) throw new InvalidOperationException("Only draft sales orders can be modified.");
    }
}
