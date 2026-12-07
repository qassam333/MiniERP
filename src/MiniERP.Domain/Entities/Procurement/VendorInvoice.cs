using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Procurement;

public sealed class VendorInvoice : CompanyEntity, IAggregateRoot
{
    private readonly List<VendorInvoiceLine> _lines = new();

    public string InvoiceNumber { get; private set; } = string.Empty;
    public string VendorInvoiceNumber { get; private set; } = string.Empty;
    public long PurchaseOrderId { get; private set; }
    public long VendorId { get; private set; }
    public DateTime InvoiceDate { get; private set; }
    public DateTime? DueDate { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public VendorInvoiceStatus Status { get; private set; } = VendorInvoiceStatus.Draft;
    public decimal TotalAmount { get; private set; }
    public string? Notes { get; private set; }

    public IReadOnlyCollection<VendorInvoiceLine> Lines => _lines.AsReadOnly();

    private VendorInvoice() { }

    public VendorInvoice(long companyId, string dataAreaId, string invoiceNumber, string vendorInvoiceNumber, long purchaseOrderId, long vendorId, DateTime invoiceDate, DateTime? dueDate, string currencyCode, string? notes)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(invoiceNumber)) throw new ArgumentException("Invoice number is required.", nameof(invoiceNumber));
        if (string.IsNullOrWhiteSpace(vendorInvoiceNumber)) throw new ArgumentException("Vendor invoice number is required.", nameof(vendorInvoiceNumber));
        if (purchaseOrderId <= 0) throw new ArgumentException("Purchase order is required.", nameof(purchaseOrderId));
        if (vendorId <= 0) throw new ArgumentException("Vendor is required.", nameof(vendorId));
        if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency is required.", nameof(currencyCode));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        VendorInvoiceNumber = vendorInvoiceNumber.Trim();
        PurchaseOrderId = purchaseOrderId;
        VendorId = vendorId;
        InvoiceDate = invoiceDate.Date;
        DueDate = dueDate?.Date;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        Status = VendorInvoiceStatus.Draft;
    }

    public void AddLine(long purchaseOrderLineId, long productId, decimal quantity, decimal unitPrice)
    {
        if (Status != VendorInvoiceStatus.Draft) throw new InvalidOperationException("Only draft invoices can be changed.");
        if (_lines.Any(l => l.PurchaseOrderLineId == purchaseOrderLineId))
            throw new InvalidOperationException("The same purchase order line cannot be invoiced twice in one invoice.");
        _lines.Add(new VendorInvoiceLine(CompanyId, DataAreaId, purchaseOrderLineId, productId, quantity, unitPrice));
        TotalAmount = _lines.Sum(l => l.LineAmount);
    }

    public void Post()
    {
        if (Status != VendorInvoiceStatus.Draft) throw new InvalidOperationException("Only draft invoices can be posted.");
        if (_lines.Count == 0) throw new InvalidOperationException("Cannot post an invoice without lines.");
        Status = VendorInvoiceStatus.Posted;
    }
}
