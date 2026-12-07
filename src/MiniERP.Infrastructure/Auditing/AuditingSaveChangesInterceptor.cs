using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Domain.Common;
using MiniERP.Domain.Entities.System;

namespace MiniERP.Infrastructure.Auditing;

public sealed class AuditingSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly ICurrentUserContext _user;
    private readonly ICurrentCompanyContext _company;
    private readonly IDateTime _clock;

    public AuditingSaveChangesInterceptor(ICurrentUserContext user, ICurrentCompanyContext company, IDateTime clock)
    {
        _user = user;
        _company = company;
        _clock = clock;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        ApplyAuditing(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        ApplyAuditing(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void ApplyAuditing(DbContext? context)
    {
        if (context is null) return;

        var utcNow = _clock.UtcNow;
        var userId = _user.UserId;
        var userName = _user.UserName;

        foreach (var entry in context.ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property(nameof(AuditableEntity.CreatedDateTime)).CurrentValue = utcNow;
                entry.Property(nameof(AuditableEntity.CreatedBy)).CurrentValue = userId;
                entry.Property(nameof(AuditableEntity.ModifiedDateTime)).CurrentValue = utcNow;
                entry.Property(nameof(AuditableEntity.ModifiedBy)).CurrentValue = userId;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property(nameof(AuditableEntity.ModifiedDateTime)).CurrentValue = utcNow;
                entry.Property(nameof(AuditableEntity.ModifiedBy)).CurrentValue = userId;
            }
        }

        // Write audit log entries for added/modified/deleted company-owned or important entities.
        var auditEntries = new List<AuditLog>();
        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog) continue;
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var entityName = entry.Entity.GetType().Name;
            var key = entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue?.ToString();
            var action = entry.State switch
            {
                EntityState.Added => "Created",
                EntityState.Modified => "Modified",
                EntityState.Deleted => "Deleted",
                _ => "Changed"
            };

            long? companyId = null;
            string? dataAreaId = null;
            if (entry.Entity is CompanyEntity ce)
            {
                companyId = ce.CompanyId;
                dataAreaId = ce.DataAreaId;
            }
            else if (entry.Entity is Company c)
            {
                companyId = c.RecId == 0 ? null : c.RecId;
                dataAreaId = c.DataAreaId;
            }

            auditEntries.Add(new AuditLog(utcNow, userId, userName, companyId, dataAreaId, action, entityName, key, null));
        }

        if (auditEntries.Count > 0)
            context.Set<AuditLog>().AddRange(auditEntries);
    }
}
