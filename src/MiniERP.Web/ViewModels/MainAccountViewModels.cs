namespace MiniERP.Web.ViewModels;

public sealed class MainAccountListViewModel
{
    public IReadOnlyList<MainAccountRowViewModel> Items { get; init; } = [];
}

public sealed class MainAccountRowViewModel
{
    public long RecId { get; init; }
    public string AccountNumber { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string AccountType { get; init; } = string.Empty;
    public bool IsActive { get; init; }
    public bool IsSystem { get; init; }
}

public sealed class MainAccountEditViewModel
{
    public long? RecId { get; set; }
    public string AccountNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string AccountType { get; set; } = "Asset";
    public bool IsActive { get; set; } = true;
    public bool IsSystem { get; set; }
}
