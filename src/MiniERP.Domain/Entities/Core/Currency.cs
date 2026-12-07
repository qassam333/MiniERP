using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Core;

/// <summary>
/// Currency master data. Global (not company-scoped) so all legal entities can reference the same ISO codes.
/// </summary>
public sealed class Currency : AuditableEntity, IAggregateRoot
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string Symbol { get; private set; } = string.Empty;
    public int DecimalPlaces { get; private set; } = 3;
    public bool IsActive { get; private set; } = true;
    public bool IsBaseCurrency { get; private set; }

    private Currency() { }

    public Currency(string code, string name, string symbol, int decimalPlaces = 3, bool isActive = true, bool isBaseCurrency = false)
    {
        Update(code, name, symbol, decimalPlaces, isActive, isBaseCurrency);
    }

    public void Update(string code, string name, string symbol, int decimalPlaces, bool isActive, bool isBaseCurrency)
    {        if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Currency code is required.", nameof(code));
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Currency name is required.", nameof(name));
        if (decimalPlaces is < 0 or > 8) throw new ArgumentOutOfRangeException(nameof(decimalPlaces), "Decimal places must be between 0 and 8.");

        Code = code.Trim().ToUpperInvariant();
        Name = name.Trim();
        Symbol = (symbol ?? string.Empty).Trim();
        DecimalPlaces = decimalPlaces;
        IsActive = isActive;
        IsBaseCurrency = isBaseCurrency;
    }

    public void SetBaseCurrency(bool isBaseCurrency) => IsBaseCurrency = isBaseCurrency;
}
