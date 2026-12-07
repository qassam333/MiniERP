using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Enums;

namespace MiniERP.UnitTests.Domain;

public class VendorInvoiceMatchingTests
{
    [Fact]
    public void ApplyInvoice_TracksInvoicedQty_AndMarksPoInvoicedWhenFullyMatched()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");
        po.ReplaceLines(new[] { (ProductId: 100L, Quantity: 5m, UnitPrice: 2m) });
        typeof(MiniERP.Domain.Common.Entity).GetProperty("RecId")!.SetValue(po.Lines.Single(), 1L);

        po.Submit(); po.Approve(); po.Confirm();
        po.ApplyReceipt(1L, 5m);
        Assert.Equal(PurchaseOrderStatus.Received, po.Status);

        po.ApplyInvoice(1L, 2m);
        Assert.Equal(2m, po.Lines.Single().InvoicedQuantity);
        Assert.Equal(3m, po.Lines.Single().RemainingToInvoiceQuantity);
        Assert.Equal(PurchaseOrderStatus.Received, po.Status);

        po.ApplyInvoice(1L, 3m);
        Assert.Equal(PurchaseOrderStatus.Invoiced, po.Status);
        Assert.Equal(0m, po.Lines.Single().RemainingToInvoiceQuantity);
    }

    [Fact]
    public void ApplyInvoice_RejectsOverInvoicing()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");
        po.ReplaceLines(new[] { (ProductId: 100L, Quantity: 5m, UnitPrice: 2m) });
        typeof(MiniERP.Domain.Common.Entity).GetProperty("RecId")!.SetValue(po.Lines.Single(), 1L);
        po.Submit(); po.Approve(); po.Confirm();
        po.ApplyReceipt(1L, 3m);

        Assert.Throws<InvalidOperationException>(() => po.ApplyInvoice(1L, 4m));
    }
}
