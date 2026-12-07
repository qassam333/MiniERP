namespace MiniERP.Domain.Common;

/// <summary>
/// Base type for all persisted entities. Uses AX-inspired conventions (RecId, DataAreaId, audit fields).
/// </summary>
public abstract class Entity
{
    public long RecId { get; protected set; }
}
