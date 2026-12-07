namespace MiniERP.Domain.Enums;

public enum SalesOrderStatus
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Rejected = 3,
    Reserved = 4,
    PartiallyShipped = 5,
    Shipped = 6,
    Invoiced = 7,
    Closed = 8,
    Cancelled = 9
}
