namespace MiniERP.Domain.Entities.System;

using MiniERP.Domain.Common;

/// <summary>
/// Assigns an application user to a legal entity. Company access is enforced server-side.
/// </summary>
public sealed class UserCompany : AuditableEntity
{
    public string UserId { get; private set; } = string.Empty;
    public long CompanyId { get; private set; }
    public bool IsDefault { get; private set; }

    private UserCompany() { }

    public UserCompany(string userId, long companyId, bool isDefault = false)
    {
        if (string.IsNullOrWhiteSpace(userId)) throw new ArgumentException("UserId is required.", nameof(userId));
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        UserId = userId;
        CompanyId = companyId;
        IsDefault = isDefault;
    }

    public void SetDefault(bool isDefault) => IsDefault = isDefault;
}
