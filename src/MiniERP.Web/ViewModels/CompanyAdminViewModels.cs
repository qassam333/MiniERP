namespace MiniERP.Web.ViewModels;

public sealed class CompanyListViewModel
{
    public IReadOnlyList<CompanyRowViewModel> Companies { get; set; } = Array.Empty<CompanyRowViewModel>();
}

public sealed class CompanyRowViewModel
{
    public long RecId { get; set; }
    public string DataAreaId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? LegalName { get; set; }
    public string DefaultCurrencyCode { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}

public sealed class CompanyEditViewModel
{
    public long? RecId { get; set; }

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(10)]
    public string DataAreaId { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.StringLength(200)]
    public string? LegalName { get; set; }

    [System.ComponentModel.DataAnnotations.Required, System.ComponentModel.DataAnnotations.StringLength(3, MinimumLength = 3)]
    public string DefaultCurrencyCode { get; set; } = "KWD";

    public bool IsActive { get; set; } = true;
}
