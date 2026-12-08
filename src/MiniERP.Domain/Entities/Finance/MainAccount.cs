using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Finance;

public sealed class MainAccount : CompanyEntity, IAggregateRoot
{
    public string AccountNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public MainAccountType AccountType { get; private set; }
    public bool IsActive { get; private set; } = true;
    public bool IsSystem { get; private set; }

    private MainAccount() { }

    public MainAccount(long companyId, string dataAreaId, string accountNumber, string name, MainAccountType accountType, bool isSystem = false)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(accountNumber)) throw new ArgumentException("Account number is required.", nameof(accountNumber));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        AccountNumber = accountNumber.Trim().ToUpperInvariant();
        Name = name.Trim();
        AccountType = accountType;
        IsSystem = isSystem;
        IsActive = true;
    }

    public void Update(string name, MainAccountType accountType, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Name is required.", nameof(name));
        Name = name.Trim();
        AccountType = accountType;
        IsActive = isActive;
    }
}
