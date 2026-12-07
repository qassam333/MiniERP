using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Sales;

public sealed class CustomerInvoice : CompanyEntity, IAggregateRoot
{
    private readonly List<CustomerInvoiceLine> _lines = new();

    public string InvoiceNumber { get; private set; } = string.Empty;
    public long SalesOrderId { get; private set; }
    public long CustomerId { get; private set; }
    public DateTime InvoiceDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public string CurrencyCode { get; private set; } = string.Empty;
    public CustomerInvoiceStatus Status { get; private set; } = CustomerInvoiceStatus.Posted;
    public decimal TotalAmount { get; private set; }
    public decimal PaidAmount { get; private set; }

    public IReadOnlyCollection<CustomerInvoiceLine> Lines => _lines.AsReadOnly();

    private CustomerInvoice() { }

    public CustomerInvoice(long companyId, string dataAreaId, string invoiceNumber, long salesOrderId, long customerId, DateTime invoiceDate, DateTime dueDate, string currencyCode)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(invoiceNumber)) throw new ArgumentException("Invoice number is required.", nameof(invoiceNumber));
        if (salesOrderId <= 0) throw new ArgumentException("Sales order is required.", nameof(salesOrderId));
        if (customerId <= 0) throw new ArgumentException("Customer is required.", nameof(customerId));
        if (string.IsNullOrWhiteSpace(currencyCode)) throw new ArgumentException("Currency is required.", nameof(currencyCode));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant();
        SalesOrderId = salesOrderId;
        CustomerId = customerId;
        InvoiceDate = invoiceDate.Date;
        DueDate = dueDate.Date;
        CurrencyCode = currencyCode.Trim().ToUpperInvariant();
        Status = CustomerInvoiceStatus.Posted;
    }

    public void AddLine(long salesOrderLineId, long productId, decimal quantity, decimal unitPrice, decimal discountPercent)
    {
        _lines.Add(new CustomerInvoiceLine(CompanyId, DataAreaId, salesOrderLineId, productId, quantity, unitPrice, discountPercent));
        TotalAmount = _lines.Sum(x => x.LineAmount);
    }

    public void ApplyPayment(decimal amount)
    {
        if (amount <= 0) throw new ArgumentException("Payment amount must be greater than zero.", nameof(amount));
        if (Status == CustomerInvoiceStatus.Cancelled) throw new InvalidOperationException("Cancelled invoice cannot be paid.");
        if (PaidAmount + amount > TotalAmount) throw new InvalidOperationException("Payment exceeds invoice total.");
        PaidAmount += amount;
        Status = PaidAmount == TotalAmount ? CustomerInvoiceStatus.Paid : CustomerInvoiceStatus.PartiallyPaid;
    }
}

public sealed class CustomerInvoiceLine : CompanyEntity
{
    public long CustomerInvoiceId { get; private set; }
    public long SalesOrderLineId { get; private set; }
    public long ProductId { get; private set; }
    public decimal Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }
    public decimal DiscountPercent { get; private set; }
    public decimal LineAmount { get; private set; }

    private CustomerInvoiceLine() { }

    internal CustomerInvoiceLine(long companyId, string dataAreaId, long salesOrderLineId, long productId, decimal quantity, decimal unitPrice, decimal discountPercent)
    {
        if (salesOrderLineId <= 0) throw new ArgumentException("Sales order line is required.", nameof(salesOrderLineId));
        if (productId <= 0) throw new ArgumentException("Product is required.", nameof(productId));
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (unitPrice < 0) throw new ArgumentException("Unit price cannot be negative.", nameof(unitPrice));

        CompanyId = companyId;
        DataAreaId = dataAreaId;
        SalesOrderLineId = salesOrderLineId;
        ProductId = productId;
        Quantity = quantity;
        UnitPrice = unitPrice;
        DiscountPercent = discountPercent;
        var gross = Quantity * UnitPrice;
        LineAmount = decimal.Round(gross - (gross * (DiscountPercent / 100m)), 2, MidpointRounding.AwayFromZero);
    }
}
