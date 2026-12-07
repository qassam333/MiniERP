namespace MiniERP.Domain.Enums;

public enum InventoryTransactionType
{
    PurchaseReceipt = 1,
    SalesShipment = 2,
    TransferReceipt = 3,
    TransferIssue = 4,
    PositiveAdjustment = 5,
    NegativeAdjustment = 6,
    OpeningBalance = 7
}
