namespace MiniERP.Domain.Common;

public abstract class AuditableEntity : Entity
{
    public DateTime CreatedDateTime { get; protected set; }
    public string? CreatedBy { get; protected set; }
    public DateTime? ModifiedDateTime { get; protected set; }
    public string? ModifiedBy { get; protected set; }
    public byte[]? RowVersion { get; protected set; }
}
