namespace MiniERP.Web.ViewModels;

public sealed class SelectCompanyViewModel
{
    public long? SelectedCompanyId { get; set; }
    public IReadOnlyList<CompanyOptionViewModel> Companies { get; set; } = Array.Empty<CompanyOptionViewModel>();
}

public sealed class CompanyOptionViewModel
{
    public long CompanyId { get; set; }
    public string DataAreaId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
}
