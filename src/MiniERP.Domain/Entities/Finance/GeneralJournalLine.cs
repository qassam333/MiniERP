using MiniERP.Domain.Common;

namespace MiniERP.Domain.Entities.Finance;

public sealed class GeneralJournalLine : CompanyEntity
{
    public long GeneralJournalId { get; private set; }
    public int LineNumber { get; private set; }
    public long MainAccountId { get; private set; }
    public decimal DebitAmount { get; private set; }
    public decimal CreditAmount { get; private set; }
    public string? Description { get; private set; }

    private GeneralJournalLine() { }

    internal GeneralJournalLine(long companyId, string dataAreaId, int lineNumber, long mainAccountId, decimal debitAmount, decimal creditAmount, string? description)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (lineNumber <= 0) throw new ArgumentException("Line number must be positive.", nameof(lineNumber));
        if (mainAccountId <= 0) throw new ArgumentException("Account is required.", nameof(mainAccountId));
        if (debitAmount < 0 || creditAmount < 0) throw new ArgumentException("Amounts cannot be negative.");
        if (debitAmount > 0 && creditAmount > 0) throw new ArgumentException("A line cannot have both debit and credit.");
        if (debitAmount == 0 && creditAmount == 0) throw new ArgumentException("A line must have a debit or credit amount.");

        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        LineNumber = lineNumber;
        MainAccountId = mainAccountId;
        DebitAmount = decimal.Round(debitAmount, 2, MidpointRounding.AwayFromZero);
        CreditAmount = decimal.Round(creditAmount, 2, MidpointRounding.AwayFromZero);
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
    }
}
