namespace MiniERP.Domain.Entities.System;

using MiniERP.Domain.Common;

public sealed class AuditLog : Entity
{
    public DateTime OccurredOnUtc { get; private set; }
    public string? UserId { get; private set; }
    public string? UserName { get; private set; }
    public long? CompanyId { get; private set; }
    public string? DataAreaId { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public string? EntityId { get; private set; }
    public string? Details { get; private set; }

    private AuditLog() { }

    public AuditLog(DateTime occurredOnUtc, string? userId, string? userName, long? companyId, string? dataAreaId,
        string action, string entityName, string? entityId, string? details)
    {
        OccurredOnUtc = occurredOnUtc;
        UserId = userId;
        UserName = userName;
        CompanyId = companyId;
        DataAreaId = dataAreaId;
        Action = action;
        EntityName = entityName;
        EntityId = entityId;
        Details = details;
    }
}
