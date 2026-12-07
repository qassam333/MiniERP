namespace MiniERP.Application.Common.Interfaces;

public interface IInventoryService
{
    Task ReceiveAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long? referenceId, string? referenceNumber, string? notes, CancellationToken cancellationToken = default);
    Task IssueAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long? referenceId, string? referenceNumber, string? notes, CancellationToken cancellationToken = default);
    Task AdjustAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal deltaQuantity, string reason, string? referenceNumber, CancellationToken cancellationToken = default);
    Task TransferAsync(long companyId, string dataAreaId, long productId, long fromWarehouseId, long toWarehouseId, decimal quantity, string? referenceNumber, string? notes, CancellationToken cancellationToken = default);
    Task ReserveAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long referenceId, int? referenceLineNumber, CancellationToken cancellationToken = default);
}
