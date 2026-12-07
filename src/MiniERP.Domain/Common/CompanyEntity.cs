namespace MiniERP.Domain.Common;

/// <summary>
/// Base type for entities owned by a legal entity (company).
/// </summary>
public abstract class CompanyEntity : AuditableEntity
{
    public long CompanyId { get; protected set; }
    public string DataAreaId { get; protected set; } = string.Empty;
}
