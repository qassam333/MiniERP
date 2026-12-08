using Microsoft.AspNetCore.Mvc.Rendering;

namespace MiniERP.Web.ViewModels;

public sealed class GeneralJournalListViewModel
{
    public IReadOnlyList<GeneralJournalRowViewModel> Items { get; init; } = [];
}

public sealed class GeneralJournalRowViewModel
{
    public long RecId { get; init; }
    public string JournalNumber { get; init; } = string.Empty;
    public DateTime JournalDate { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
}

public sealed class GeneralJournalLineInputModel
{
    public long MainAccountId { get; set; }
    public decimal DebitAmount { get; set; }
    public decimal CreditAmount { get; set; }
    public string? Description { get; set; }
}

public sealed class GeneralJournalEditViewModel
{
    public long? RecId { get; set; }
    public string? JournalNumber { get; set; }
    public DateTime JournalDate { get; set; } = DateTime.UtcNow.Date;
    public string Description { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public List<GeneralJournalLineInputModel> Lines { get; set; } = [new(), new()];
    public IReadOnlyList<SelectListItem> Accounts { get; set; } = [];
}

public sealed class GeneralJournalDetailsViewModel
{
    public long RecId { get; init; }
    public string JournalNumber { get; init; } = string.Empty;
    public DateTime JournalDate { get; init; }
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime? PostedAtUtc { get; init; }
    public string? PostedBy { get; init; }
    public decimal TotalDebit { get; init; }
    public decimal TotalCredit { get; init; }
    public IReadOnlyList<GeneralJournalLineRowViewModel> Lines { get; init; } = [];
}

public sealed class GeneralJournalLineRowViewModel
{
    public int LineNumber { get; init; }
    public string Account { get; init; } = string.Empty;
    public decimal DebitAmount { get; init; }
    public decimal CreditAmount { get; init; }
    public string? Description { get; init; }
}
