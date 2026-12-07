using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Infrastructure.Services;

public sealed class InventoryService : IInventoryService
{
    private readonly MiniErpDbContext _db;

    public InventoryService(MiniErpDbContext db)
    {
        _db = db;
    }

    public async Task ReceiveAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long? referenceId, string? referenceNumber, string? notes, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        await EnsureWarehouseAsync(companyId, warehouseId, cancellationToken);
        var onHand = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, warehouseId, cancellationToken);
        onHand.ApplyQuantityDelta(quantity);
        _db.InventoryTransactions.Add(new InventoryTransaction(companyId, dataAreaId, DateTime.UtcNow, InventoryTransactionType.Receipt, productId, warehouseId, null, quantity, referenceType, referenceId, referenceNumber, notes));
    }

    public async Task IssueAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long? referenceId, string? referenceNumber, string? notes, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        await EnsureWarehouseAsync(companyId, warehouseId, cancellationToken);
        var onHand = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, warehouseId, cancellationToken);
        onHand.ApplyQuantityDelta(-quantity);
        _db.InventoryTransactions.Add(new InventoryTransaction(companyId, dataAreaId, DateTime.UtcNow, InventoryTransactionType.Issue, productId, warehouseId, null, -quantity, referenceType, referenceId, referenceNumber, notes));
    }

    public async Task AdjustAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal deltaQuantity, string reason, string? referenceNumber, CancellationToken cancellationToken = default)
    {
        if (deltaQuantity == 0) throw new ArgumentException("Adjustment quantity cannot be zero.", nameof(deltaQuantity));
        await EnsureWarehouseAsync(companyId, warehouseId, cancellationToken);
        var onHand = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, warehouseId, cancellationToken);
        onHand.ApplyQuantityDelta(deltaQuantity);
        var type = deltaQuantity > 0 ? InventoryTransactionType.AdjustmentIn : InventoryTransactionType.AdjustmentOut;
        _db.InventoryTransactions.Add(new InventoryTransaction(companyId, dataAreaId, DateTime.UtcNow, type, productId, warehouseId, null, deltaQuantity, "Adjustment", null, referenceNumber, reason));
    }

    public async Task TransferAsync(long companyId, string dataAreaId, long productId, long fromWarehouseId, long toWarehouseId, decimal quantity, string? referenceNumber, string? notes, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        if (fromWarehouseId == toWarehouseId) throw new ArgumentException("Source and destination warehouses must be different.");

        await EnsureWarehouseAsync(companyId, fromWarehouseId, cancellationToken);
        await EnsureWarehouseAsync(companyId, toWarehouseId, cancellationToken);

        var from = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, fromWarehouseId, cancellationToken);
        var to = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, toWarehouseId, cancellationToken);

        from.ApplyQuantityDelta(-quantity);
        to.ApplyQuantityDelta(quantity);

        var now = DateTime.UtcNow;
        _db.InventoryTransactions.Add(new InventoryTransaction(companyId, dataAreaId, now, InventoryTransactionType.TransferOut, productId, fromWarehouseId, null, -quantity, "Transfer", null, referenceNumber, notes));
        _db.InventoryTransactions.Add(new InventoryTransaction(companyId, dataAreaId, now, InventoryTransactionType.TransferIn, productId, toWarehouseId, null, quantity, "Transfer", null, referenceNumber, notes));
    }

    public async Task ReserveAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long referenceId, int? referenceLineNumber, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        await EnsureWarehouseAsync(companyId, warehouseId, cancellationToken);
        var onHand = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, warehouseId, cancellationToken);
        onHand.Reserve(quantity);
        _db.InventoryReservations.Add(new InventoryReservation(companyId, dataAreaId, productId, warehouseId, quantity, referenceType, referenceId, referenceLineNumber));
    }

    private async Task EnsureWarehouseAsync(long companyId, long warehouseId, CancellationToken ct)
    {
        var exists = await _db.Warehouses.AnyAsync(x => x.RecId == warehouseId && x.CompanyId == companyId && x.IsActive, ct);
        if (!exists) throw new InvalidOperationException("Warehouse was not found for the active company.");
    }

    private async Task<InventoryOnHand> GetOrCreateOnHandAsync(long companyId, string dataAreaId, long productId, long warehouseId, CancellationToken ct)
    {
        var local = _db.InventoryOnHands.Local.FirstOrDefault(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == warehouseId && x.LocationId == null);
        if (local is not null) return local;

        var onHand = await _db.InventoryOnHands.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == warehouseId && x.LocationId == null, ct);
        if (onHand is not null) return onHand;

        onHand = new InventoryOnHand(companyId, dataAreaId, productId, warehouseId, null);
        _db.InventoryOnHands.Add(onHand);
        return onHand;
    }
}
