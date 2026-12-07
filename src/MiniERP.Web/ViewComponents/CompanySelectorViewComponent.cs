using Microsoft.AspNetCore.Mvc;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.ViewComponents;

public sealed class CompanySelectorViewComponent : ViewComponent
{
    private readonly ICompanyContextService _companyContext;

    public CompanySelectorViewComponent(ICompanyContextService companyContext)
    {
        _companyContext = companyContext;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var companies = await _companyContext.GetAccessibleCompaniesAsync();
        var active = await _companyContext.GetActiveCompanyAsync();

        var model = new CompanySelectorViewModel
        {
            ActiveCompanyId = active?.CompanyId,
            ActiveCompanyLabel = active is null
                ? "No company"
                : $"{active.DataAreaId} - {active.Name}",
            Companies = companies.Select(c => new CompanyOptionViewModel
            {
                CompanyId = c.CompanyId,
                DataAreaId = c.DataAreaId,
                Name = c.Name,
                IsDefault = c.IsDefault
            }).ToList()
        };

        return View(model);
    }
}
