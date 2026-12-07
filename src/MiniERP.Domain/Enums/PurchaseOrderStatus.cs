namespace MiniERP.Domain.Enums;

public enum PurchaseOrderStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Confirmed = 4,
    Cancelled = 5,
    PartiallyReceived = 6,
    Received = 7,
    Invoiced = 8
}
