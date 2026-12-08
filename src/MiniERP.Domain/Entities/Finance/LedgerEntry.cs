using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Finance;

public sealed class LedgerEntry : CompanyEntity
{
    public DateTime PostingDate { get; private set; }
    public long MainAccountId { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public LedgerEntrySourceType SourceType { get; private set; }
    public string SourceNumber { get; private set; } = string.Empty;
    public long? SourceId { get; private set; }
    public string? Reference { get; private set; }

    private LedgerEntry() { }

    public LedgerEntry(long companyId, string dataAreaId, DateTime postingDate, long mainAccountId, decimal debitAmount, decimal creditAmount,
        string description, LedgerEntrySourceType sourceType, string sourceNumber, long? sourceId = null, string? reference = null)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (mainAccountId <= 0) throw new ArgumentException("Account is required.", nameof(mainAccountId));
        if (debitAmount < 0 || creditAmount < 0) throw new ArgumentException("Amounts cannot be negative.");
        if (debitAmount > 0 && creditAmount > 0) throw new ArgumentException("Entry cannot have both debit and credit.");
        if (debitAmount == 0 && creditAmount == 0) throw new ArgumentException("Entry must have debit or credit.");
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description is required.", nameof(description));
        if (string.IsNullOrWhiteSpace(sourceNumber)) throw new ArgumentException("Source number is required.", nameof(sourceNumber));

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        PostingDate = postingDate.Date;
        MainAccountId = mainAccountId;
        DebitAmount = decimal.Round(debitAmount, 2, MidpointRounding.AwayFromZero);
        CreditAmount = decimal.Round(creditAmount, 2, MidpointRounding.AwayFromZero);
        Description = description.Trim();
        SourceType = sourceType;
        SourceNumber = sourceNumber.Trim();
        SourceId = sourceId;
        Reference = string.IsNullOrWhiteSpace(reference) ? null : reference.Trim();
    }
}
