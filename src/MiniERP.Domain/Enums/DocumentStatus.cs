namespace MiniERP.Domain.Enums;

public enum DocumentStatus
{
    Draft = 0,
    Submitted = 10,
    Approved = 20,
    Rejected = 30,
    PartiallyProcessed = 40,
    Completed = 50,
    Invoiced = 60,
    Closed = 70,
    Cancelled = 90
}
