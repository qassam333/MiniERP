namespace MiniERP.Web.ViewModels;

public sealed class CompanySelectorViewModel
{
    public long? ActiveCompanyId { get; set; }
    public string ActiveCompanyLabel { get; set; } = "No company";
    public IReadOnlyList<CompanyOptionViewModel> Companies { get; set; } = Array.Empty<CompanyOptionViewModel>();
}
