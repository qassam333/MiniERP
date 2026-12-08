using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

namespace MiniERP.Domain.Entities.Finance;

public sealed class GeneralJournal : CompanyEntity, IAggregateRoot
{
    private readonly List<GeneralJournalLine> _lines = [];

    public string JournalNumber { get; private set; } = string.Empty;
    public DateTime JournalDate { get; private set; }
    public string Description { get; private set; } = string.Empty;
    public JournalStatus Status { get; private set; } = JournalStatus.Draft;
    public DateTime? PostedAtUtc { get; private set; }
    public string? PostedBy { get; private set; }

    public IReadOnlyCollection<GeneralJournalLine> Lines => _lines.AsReadOnly();

    private GeneralJournal() { }

    public GeneralJournal(long companyId, string dataAreaId, string journalNumber, DateTime journalDate, string description)
    {
        if (companyId <= 0) throw new ArgumentException("CompanyId is required.", nameof(companyId));
        if (string.IsNullOrWhiteSpace(dataAreaId)) throw new ArgumentException("DataAreaId is required.", nameof(dataAreaId));
        if (string.IsNullOrWhiteSpace(journalNumber)) throw new ArgumentException("Journal number is required.", nameof(journalNumber));
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description is required.", nameof(description));
        CompanyId = companyId;
        DataAreaId = dataAreaId.Trim().ToUpperInvariant();
        JournalNumber = journalNumber.Trim().ToUpperInvariant();
        JournalDate = journalDate.Date;
        Description = description.Trim();
        Status = JournalStatus.Draft;
    }

    public void UpdateHeader(DateTime journalDate, string description)
    {
        EnsureDraft();
        if (string.IsNullOrWhiteSpace(description)) throw new ArgumentException("Description is required.", nameof(description));
        JournalDate = journalDate.Date;
        Description = description.Trim();
    }

    public void ReplaceLines(IEnumerable<(long AccountId, decimal Debit, decimal Credit, string? Description)> lines)
    {
        EnsureDraft();
        _lines.Clear();
        var lineNo = 1;
        foreach (var l in lines)
            _lines.Add(new GeneralJournalLine(CompanyId, DataAreaId, lineNo++, l.AccountId, l.Debit, l.Credit, l.Description));
        if (_lines.Count < 2) throw new InvalidOperationException("Journal must contain at least two lines.");
        ValidateBalanced();
    }

    public void MarkPosted(string? postedBy)
    {
        EnsureDraft();
        if (_lines.Count < 2) throw new InvalidOperationException("Journal must contain at least two lines.");
        ValidateBalanced();
        Status = JournalStatus.Posted;
        PostedAtUtc = DateTime.UtcNow;
        PostedBy = string.IsNullOrWhiteSpace(postedBy) ? null : postedBy.Trim();
    }

    public decimal TotalDebit => _lines.Sum(x => x.DebitAmount);
    public decimal TotalCredit => _lines.Sum(x => x.CreditAmount);

    private void ValidateBalanced()
    {
        if (TotalDebit != TotalCredit) throw new InvalidOperationException("Total debits must equal total credits.");
        if (TotalDebit <= 0) throw new InvalidOperationException("Journal total must be greater than zero.");
    }

    private void EnsureDraft()
    {
        if (Status != JournalStatus.Draft) throw new InvalidOperationException("Only draft journals can be modified.");
    }
}
