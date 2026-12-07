namespace MiniERP.Domain.Entities.System;

using MiniERP.Domain.Common;

public sealed class Company : AuditableEntity, IAggregateRoot
{
    public string DataAreaId { get; private set; } = string.Empty; // AX-inspired company code
    public string Name { get; private set; } = string.Empty;
    public string? LegalName { get; private set; }
    public string DefaultCurrencyCode { get; private set; } = "KWD";
    public bool IsActive { get; private set; } = true;

    private Company() { }

    public Company(string dataAreaId, string name, string defaultCurrencyCode = "KWD", string? legalName = null)
    {
        SetIdentity(dataAreaId, name, defaultCurrencyCode, legalName);
    }

    public void Update(string name, string defaultCurrencyCode, string? legalName, bool isActive)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Company name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(defaultCurrencyCode)) throw new ArgumentException("Currency code is required.", nameof(defaultCurrencyCode));
        Name = name.Trim();
        LegalName = string.IsNullOrWhiteSpace(legalName) ? null : legalName.Trim();
        DefaultCurrencyCode = defaultCurrencyCode.Trim().ToUpperInvariant();
        IsActive = isActive;
    }

    private void SetIdentity(string dataAreaId, string name, string defaultCurrencyCode, string? legalName)
    {
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Company name is required.", nameof(name));
        if (string.IsNullOrWhiteSpace(defaultCurrencyCode)) throw new ArgumentException("Currency code is required.", nameof(defaultCurrencyCode));

        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        Name = name.Trim();
        LegalName = string.IsNullOrWhiteSpace(legalName) ? null : legalName.Trim();
        DefaultCurrencyCode = defaultCurrencyCode.Trim().ToUpperInvariant();
    }
}
