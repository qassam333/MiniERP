using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Core;

/// <summary>
/// Customer master. Company-scoped; account number is unique per company.
/// </summary>
public sealed class Customer : CompanyEntity, IAggregateRoot
{
    public string AccountNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? ContactName { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? CurrencyCode { get; private set; }
    public int PaymentTermsDays { get; private set; }
    public decimal CreditLimit { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Customer() { }

    public Customer(long companyId, string dataAreaId, string accountNumber, string name)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        Update(accountNumber, name, null, null, null, null, 0, 0, true);
    }

    public void Update(string accountNumber, string name, string? contactName, string? email, string? phone,
        string? currencyCode, int paymentTermsDays, decimal creditLimit, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(accountNumber)) throw new ArgumentException("Account number is required.", nameof(accountNumber));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Customer name is required.", nameof(name));
        if (paymentTermsDays < 0) throw new ArgumentOutOfRangeException(nameof(paymentTermsDays), "Payment terms cannot be negative.");
        if (creditLimit < 0) throw new ArgumentOutOfRangeException(nameof(creditLimit), "Credit limit cannot be negative.");

        AccountNumber = accountNumber.Trim().ToUpperInvariant();
        Name = name.Trim();
        ContactName = NormalizeOptional(contactName);
        Email = NormalizeOptional(email);
        Phone = NormalizeOptional(phone);
        CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? null : currencyCode.Trim().ToUpperInvariant();
        PaymentTermsDays = paymentTermsDays;
        CreditLimit = creditLimit;
        IsActive = isActive;
    }

    private static string? NormalizeOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
