using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Enums;

namespace MiniERP.UnitTests.Domain;

public class ProductReceiptTests
{
    [Fact]
    public void ApplyReceipt_UpdatesLineAndOrderStatus_PartialThenFull()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");
        po.ReplaceLines(new[]
        {
            (ProductId: 100L, Quantity: 10m, UnitPrice: 2m),
            (ProductId: 200L, Quantity: 5m, UnitPrice: 1m)
        });
        // simulate persisted line IDs
        typeof(MiniERP.Domain.Common.Entity).GetProperty("RecId")!.SetValue(po.Lines.ElementAt(0), 1L);
        typeof(MiniERP.Domain.Common.Entity).GetProperty("RecId")!.SetValue(po.Lines.ElementAt(1), 2L);

        po.Submit();
        po.Approve();
        po.Confirm();

        po.ApplyReceipt(1L, 4m);
        Assert.Equal(PurchaseOrderStatus.PartiallyReceived, po.Status);
        Assert.Equal(4m, po.Lines.Single(l => l.RecId == 1L).ReceivedQuantity);
        Assert.Equal(6m, po.Lines.Single(l => l.RecId == 1L).RemainingQuantity);

        po.ApplyReceipt(1L, 6m);
        po.ApplyReceipt(2L, 5m);
        Assert.Equal(PurchaseOrderStatus.Received, po.Status);
        Assert.True(po.Lines.All(l => l.RemainingQuantity == 0m));
    }

    [Fact]
    public void ApplyReceipt_RejectsOverReceipt_AndUnconfirmed()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");
        po.ReplaceLines(new[] { (ProductId: 100L, Quantity: 5m, UnitPrice: 2m) });
        typeof(MiniERP.Domain.Common.Entity).GetProperty("RecId")!.SetValue(po.Lines.Single(), 1L);

        Assert.Throws<InvalidOperationException>(() => po.ApplyReceipt(1L, 1m)); // not confirmed

        po.Submit(); po.Approve(); po.Confirm();
        Assert.Throws<InvalidOperationException>(() => po.ApplyReceipt(1L, 6m));
    }
}
