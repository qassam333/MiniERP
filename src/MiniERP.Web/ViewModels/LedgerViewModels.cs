namespace MiniERP.Web.ViewModels;

public sealed class LedgerEntryRowViewModel
{
    public DateTime PostingDate { get; init; }
    public string AccountNumber { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public decimal DebitAmount { get; init; }
    public decimal CreditAmount { get; init; }
    public string Description { get; init; } = string.Empty;
    public string SourceType { get; init; } = string.Empty;
    public string SourceNumber { get; init; } = string.Empty;
    public string? Reference { get; init; }
}

public sealed class TrialBalanceRowViewModel
{
    public string AccountNumber { get; init; } = string.Empty;
    public string AccountName { get; init; } = string.Empty;
    public string AccountType { get; init; } = string.Empty;
    public decimal Debit { get; init; }
    public decimal Credit { get; init; }
    public decimal Balance { get; init; }
}

public sealed class AgingRowViewModel
{
    public string Counterparty { get; init; } = string.Empty;
    public string DocumentNumber { get; init; } = string.Empty;
    public DateTime DocumentDate { get; init; }
    public DateTime DueDate { get; init; }
    public decimal TotalAmount { get; init; }
    public decimal PaidAmount { get; init; }
    public decimal OpenAmount { get; init; }
    public string Status { get; init; } = string.Empty;
}

public sealed class FinanceLedgerViewModel
{
    public IReadOnlyList<LedgerEntryRowViewModel> Entries { get; init; } = [];
    public IReadOnlyList<TrialBalanceRowViewModel> TrialBalance { get; init; } = [];
    public IReadOnlyList<AgingRowViewModel> AccountsPayable { get; init; } = [];
    public IReadOnlyList<AgingRowViewModel> AccountsReceivable { get; init; } = [];
    public decimal TotalDebit => TrialBalance.Sum(x => x.Debit);
    public decimal TotalCredit => TrialBalance.Sum(x => x.Credit);
}
