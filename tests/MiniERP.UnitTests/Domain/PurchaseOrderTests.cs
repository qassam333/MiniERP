using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Enums;

namespace MiniERP.UnitTests.Domain;

public class PurchaseOrderTests
{
    [Fact]
    public void NewPurchaseOrder_IsDraft_AndNormalizesValues()
    {
        var po = new PurchaseOrder(1, "usmf", "po-0001", 10, new DateTime(2026, 12, 8, 15, 30, 0, DateTimeKind.Utc), "kwd");

        Assert.Equal("USMF", po.DataAreaId);
        Assert.Equal("PO-0001", po.OrderNumber);
        Assert.Equal(PurchaseOrderStatus.Draft, po.Status);
        Assert.Equal("KWD", po.CurrencyCode);
        Assert.Equal(new DateTime(2026, 12, 8), po.OrderDate);
        Assert.Equal(0m, po.TotalAmount);
    }

    [Fact]
    public void ReplaceLines_RecalculatesTotal_AndNumbersLines()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");

        po.ReplaceLines(new[]
        {
            (ProductId: 100L, Quantity: 2m, UnitPrice: 5.5m),
            (ProductId: 200L, Quantity: 1m, UnitPrice: 3m)
        });

        Assert.Equal(2, po.Lines.Count);
        Assert.Equal(14.0m, po.TotalAmount);
        Assert.Collection(po.Lines.OrderBy(l => l.LineNumber),
            l => { Assert.Equal(1, l.LineNumber); Assert.Equal(11.0m, l.LineAmount); },
            l => { Assert.Equal(2, l.LineNumber); Assert.Equal(3.0m, l.LineAmount); });
    }

    [Fact]
    public void StatusTransitions_FollowRules()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");
        po.ReplaceLines(new[] { (ProductId: 100L, Quantity: 1m, UnitPrice: 1m) });

        po.Submit();
        Assert.Equal(PurchaseOrderStatus.Submitted, po.Status);

        po.Approve();
        Assert.Equal(PurchaseOrderStatus.Approved, po.Status);

        po.Confirm();
        Assert.Equal(PurchaseOrderStatus.Confirmed, po.Status);

        Assert.Throws<InvalidOperationException>(() => po.Cancel());
    }

    [Fact]
    public void CannotSubmitWithoutLines_OrEditAfterSubmit()
    {
        var po = new PurchaseOrder(1, "USMF", "PO-0001", 10, DateTime.UtcNow.Date, "KWD");

        Assert.Throws<InvalidOperationException>(() => po.Submit());

        po.ReplaceLines(new[] { (ProductId: 100L, Quantity: 1m, UnitPrice: 1m) });
        po.Submit();

        Assert.Throws<InvalidOperationException>(() => po.UpdateHeader(10, DateTime.UtcNow.Date, null, "KWD", null));
        Assert.Throws<InvalidOperationException>(() => po.ReplaceLines(new[] { (ProductId: 100L, Quantity: 2m, UnitPrice: 1m) }));
    }
}
