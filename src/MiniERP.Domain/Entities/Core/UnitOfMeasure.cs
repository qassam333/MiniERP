using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Core;

/// <summary>
/// Unit of measure (e.g. PCS, KG, EA). Global master data referenced by products and transactions.
/// </summary>
public sealed class UnitOfMeasure : AuditableEntity, IAggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    private UnitOfMeasure() { }

    public UnitOfMeasure(string code, string name, bool isActive = true)
    {
        Update(code, name, isActive);
    }

    public void Update(string code, string name, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Unit code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Unit name is required.", nameof(name));

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        IsActive = isActive;
    }
}
