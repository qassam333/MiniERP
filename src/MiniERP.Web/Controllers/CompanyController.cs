using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class CompanyController : Controller
{
    private readonly ICompanyContextService _companyContext;

    public CompanyController(ICompanyContextService companyContext)
    {
        _companyContext = companyContext;
    }

    [HttpGet]
    public async Task<IActionResult> Select()
    {
        var companies = await _companyContext.GetAccessibleCompaniesAsync();
        var model = new SelectCompanyViewModel
        {
            SelectedCompanyId = _companyContext.CompanyId,
            Companies = companies.Select(c => new CompanyOptionViewModel
            {
                CompanyId = c.CompanyId,
                DataAreaId = c.DataAreaId,
                Name = c.Name,
                IsDefault = c.IsDefault
            }).ToList()
        };

        if (model.SelectedCompanyId is null)
        {
            var defaultCompany = model.Companies.FirstOrDefault(x => x.IsDefault);
            model.SelectedCompanyId = defaultCompany?.CompanyId ?? (model.Companies.Count > 0 ? model.Companies[0].CompanyId : null);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Select(SelectCompanyViewModel model)
    {
        if (!model.SelectedCompanyId.HasValue)
        {
            ModelState.AddModelError(nameof(model.SelectedCompanyId), "Please select a company.");
            return await Select();
        }

        var ok = await _companyContext.SetActiveCompanyAsync(model.SelectedCompanyId.Value);
        if (!ok)
        {
            ModelState.AddModelError(string.Empty, "You do not have access to the selected company.");
            return await Select();
        }

        return RedirectToAction("Index", "Home");
    }
}
