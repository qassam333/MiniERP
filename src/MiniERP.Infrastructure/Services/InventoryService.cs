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

    public async Task<InventoryReservation> ReserveAsync(long companyId, string dataAreaId, long productId, long warehouseId, decimal quantity, string referenceType, long referenceId, int? referenceLineNumber, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        await EnsureWarehouseAsync(companyId, warehouseId, cancellationToken);
        var onHand = await GetOrCreateOnHandAsync(companyId, dataAreaId, productId, warehouseId, cancellationToken);
        onHand.Reserve(quantity);
        var reservation = new InventoryReservation(companyId, dataAreaId, productId, warehouseId, quantity, referenceType, referenceId, referenceLineNumber);
        _db.InventoryReservations.Add(reservation);
        return reservation;
    }

    public async Task ReleaseReservationAsync(long companyId, long reservationId, CancellationToken cancellationToken = default)
    {
        var reservation = await _db.InventoryReservations.SingleOrDefaultAsync(x => x.RecId == reservationId && x.CompanyId == companyId, cancellationToken)
            ?? throw new InvalidOperationException("Reservation was not found.");
        if (reservation.Status != InventoryReservationStatus.Active) return;
        var onHand = await GetOrCreateOnHandAsync(companyId, reservation.DataAreaId, reservation.ProductId, reservation.WarehouseId, cancellationToken);
        onHand.ReleaseReservation(reservation.Quantity);
        reservation.Release();
    }

    public async Task ConsumeReservationAsync(long companyId, long reservationId, decimal quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) throw new ArgumentException("Quantity must be greater than zero.", nameof(quantity));
        var reservation = await _db.InventoryReservations.SingleOrDefaultAsync(x => x.RecId == reservationId && x.CompanyId == companyId, cancellationToken)
            ?? throw new InvalidOperationException("Reservation was not found.");
        if (reservation.Status != InventoryReservationStatus.Active) throw new InvalidOperationException("Only active reservations can be consumed.");
        if (quantity > reservation.Quantity) throw new InvalidOperationException("Cannot consume more than reserved quantity.");
        var onHand = await GetOrCreateOnHandAsync(companyId, reservation.DataAreaId, reservation.ProductId, reservation.WarehouseId, cancellationToken);
        onHand.ConsumeReservation(quantity);
        reservation.Consume(quantity);
        _db.InventoryTransactions.Add(new InventoryTransaction(companyId, reservation.DataAreaId, DateTime.UtcNow, InventoryTransactionType.Issue, reservation.ProductId, reservation.WarehouseId, null, -quantity, reservation.ReferenceType, reservation.ReferenceId, null, "Shipment issue (reserved)"));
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
