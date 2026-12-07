using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Procurement;

public sealed class PurchaseOrder : CompanyEntity, IAggregateRoot
{
    private readonly List<PurchaseOrderLine> _lines = new();

    public string OrderNumber { get; private set; } = string.Empty;
    public long VendorId { get; private set; }
    public DateTime OrderDate { get; private set; }
    public DateTime? RequestedDeliveryDate { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;
    public string? Notes { get; private set; }
    public decimal TotalAmount { get; private set; }

    public IReadOnlyCollection<PurchaseOrderLine> Lines => _lines.AsReadOnly();

    private PurchaseOrder() { }

    public PurchaseOrder(long companyId, string dataAreaId, string orderNumber, long vendorId, DateTime orderDate, string currencyCode)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(orderNumber)) throw new ArgumentException("Order number is required.", nameof(orderNumber));
        if (vendorId <= 0) throw new ArgumentException("Vendor is required.", nameof(vendorId));
        if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency is required.", nameof(currencyCode));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        OrderNumber = orderNumber.Trim().ToUpperInvariant();
        VendorId = vendorId;
        OrderDate = orderDate.Date;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Status = PurchaseOrderStatus.Draft;
    }

    public void UpdateHeader(long vendorId, DateTime orderDate, DateTime? requestedDeliveryDate, string currencyCode, string? notes)
    {
        EnsureDraft();
        if (vendorId <= 0) throw new ArgumentException("Vendor is required.", nameof(vendorId));
        if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency is required.", nameof(currencyCode));

        VendorId = vendorId;
        OrderDate = orderDate.Date;
        RequestedDeliveryDate = requestedDeliveryDate?.Date;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
    }

    public void ReplaceLines(IEnumerable<(long ProductId, decimal Quantity, decimal UnitPrice)> lines)
    {
        EnsureDraft();
        _lines.Clear();
        var lineNumber = 1;
        foreach (var line in lines)
        {
            _lines.Add(new PurchaseOrderLine(CompanyId, DataAreaId, lineNumber++, line.ProductId, line.Quantity, line.UnitPrice));
        }
        RecalculateTotal();
    }

    public void Submit()
    {
        EnsureDraft();
        if (_lines.Count == 0) throw new InvalidOperationException("Cannot submit a purchase order without lines.");
        Status = PurchaseOrderStatus.Submitted;
    }

    public void Approve()
    {
        if (Status != PurchaseOrderStatus.Submitted) throw new InvalidOperationException("Only submitted purchase orders can be approved.");
        Status = PurchaseOrderStatus.Approved;
    }

    public void Reject()
    {
        if (Status != PurchaseOrderStatus.Submitted) throw new InvalidOperationException("Only submitted purchase orders can be rejected.");
        Status = PurchaseOrderStatus.Rejected;
    }

    public void Confirm()
    {
        if (Status != PurchaseOrderStatus.Approved) throw new InvalidOperationException("Only approved purchase orders can be confirmed.");
        Status = PurchaseOrderStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status is PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.Cancelled or PurchaseOrderStatus.PartiallyReceived or PurchaseOrderStatus.Received or PurchaseOrderStatus.Invoiced)
            throw new InvalidOperationException("Confirmed, received, invoiced, or already cancelled purchase orders cannot be cancelled.");
        Status = PurchaseOrderStatus.Cancelled;
    }

    public void ApplyReceipt(long lineId, decimal quantity)
    {
        if (Status is not (PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.PartiallyReceived))
            throw new InvalidOperationException("Only confirmed purchase orders can be received.");
        var line = _lines.FirstOrDefault(l => l.RecId == lineId);
        if (line is null) throw new InvalidOperationException("Purchase order line was not found.");
        line.ApplyReceipt(quantity);
        Status = _lines.All(l => l.RemainingQuantity == 0m)
            ? PurchaseOrderStatus.Received
            : PurchaseOrderStatus.PartiallyReceived;
    }

    public void ApplyInvoice(long lineId, decimal quantity)
    {
        if (Status is not (PurchaseOrderStatus.PartiallyReceived or PurchaseOrderStatus.Received or PurchaseOrderStatus.Invoiced))
            throw new InvalidOperationException("Only received purchase orders can be invoiced.");
        var line = _lines.FirstOrDefault(l => l.RecId == lineId);
        if (line is null) throw new InvalidOperationException("Purchase order line was not found.");
        line.ApplyInvoice(quantity);
        if (_lines.All(l => l.RemainingQuantity == 0m) && _lines.All(l => l.RemainingToInvoiceQuantity == 0m))
            Status = PurchaseOrderStatus.Invoiced;
    }

    public void RecalculateTotal() => TotalAmount = _lines.Sum(x => x.LineAmount);

    private void EnsureDraft()
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new InvalidOperationException("Only draft purchase orders can be edited.");
    }
}
