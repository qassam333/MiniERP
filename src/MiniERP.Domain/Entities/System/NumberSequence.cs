using System.Globalization;
using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.System;

/// <summary>
/// Per-company number sequence. Used for document numbers (PO-0001, SO-0001, etc.).
/// </summary>
public sealed class NumberSequence : CompanyEntity, IAggregateRoot
{
    public string SequenceCode { get; private set; } = string.Empty;
    public string Prefix { get; private set; } = string.Empty;
    public int NextNumber { get; private set; } = 1;
    public int NumberPadding { get; private set; } = 6;

    private NumberSequence() { }

    public NumberSequence(long companyId, string dataAreaId, string sequenceCode, string prefix, int nextNumber = 1, int numberPadding = 6)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(sequenceCode)) throw new ArgumentException("Sequence code is required.", nameof(sequenceCode));
        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        SequenceCode = sequenceCode.Trim().ToUpperInvariant();
        Prefix = (prefix ?? string.Empty).Trim().ToUpperInvariant();
        NextNumber = nextNumber < 1 ? 1 : nextNumber;
        NumberPadding = numberPadding < 1 ? 6 : numberPadding;
    }

    public string AllocateNext()
    {
        var value = $"{Prefix}{NextNumber.ToString(CultureInfo.InvariantCulture).PadLeft(NumberPadding, '0')}";
        NextNumber++;
        return value;
    }
}
