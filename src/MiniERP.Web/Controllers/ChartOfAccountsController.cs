using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Finance;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class ChartOfAccountsController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;

    public ChartOfAccountsController(MiniErpDbContext db, ICompanyContextService companyContext)
    {
        _db = db;
        _companyContext = companyContext;
    }

    [Authorize(Policy = "Permission:" + Permissions.ChartOfAccountsManage)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var items = await _db.MainAccounts.Where(x => x.CompanyId == companyId.Value)
            .OrderBy(x => x.AccountNumber)
            .Select(x => new MainAccountRowViewModel { RecId = x.RecId, AccountNumber = x.AccountNumber, Name = x.Name, AccountType = x.AccountType.ToString(), IsActive = x.IsActive, IsSystem = x.IsSystem })
            .ToListAsync();
        return View(new MainAccountListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.ChartOfAccountsManage)]
    public IActionResult Create() => View("Edit", new MainAccountEditViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.ChartOfAccountsManage)]
    public async Task<IActionResult> Create(MainAccountEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        await ValidateAsync(model, ctx.Value.CompanyId);
        if (!ModelState.IsValid) return View("Edit", model);
        _db.MainAccounts.Add(new MainAccount(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.AccountNumber, model.Name, Enum.Parse<MainAccountType>(model.AccountType)));
        await _db.SaveChangesAsync();
        TempData["Success"] = "Account created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = "Permission:" + Permissions.ChartOfAccountsManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var a = await _db.MainAccounts.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (a is null) return NotFound();
        return View(new MainAccountEditViewModel { RecId = a.RecId, AccountNumber = a.AccountNumber, Name = a.Name, AccountType = a.AccountType.ToString(), IsActive = a.IsActive, IsSystem = a.IsSystem });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.ChartOfAccountsManage)]
    public async Task<IActionResult> Edit(long id, MainAccountEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var a = await _db.MainAccounts.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (a is null) return NotFound();
        model.RecId = id;
        model.IsSystem = a.IsSystem;
        await ValidateAsync(model, ctx.Value.CompanyId);
        if (!ModelState.IsValid) return View(model);
        if (a.IsSystem && !string.Equals(a.AccountNumber, model.AccountNumber.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(model.AccountNumber), "System account number cannot be changed.");
            return View(model);
        }
        a.Update(model.Name, Enum.Parse<MainAccountType>(model.AccountType), model.IsActive);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Account updated.";
        return RedirectToAction(nameof(Index));
    }

    private async Task ValidateAsync(MainAccountEditViewModel model, long companyId)
    {
        if (string.IsNullOrWhiteSpace(model.AccountNumber)) ModelState.AddModelError(nameof(model.AccountNumber), "Account number is required.");
        if (string.IsNullOrWhiteSpace(model.Name)) ModelState.AddModelError(nameof(model.Name), "Name is required.");
        if (!Enum.TryParse<MainAccountType>(model.AccountType, out _)) ModelState.AddModelError(nameof(model.AccountType), "Account type is invalid.");
        var number = (model.AccountNumber ?? string.Empty).Trim().ToUpperInvariant();
        var exists = await _db.MainAccounts.AnyAsync(x => x.CompanyId == companyId && x.AccountNumber == number && (!model.RecId.HasValue || x.RecId != model.RecId.Value));
        if (exists) ModelState.AddModelError(nameof(model.AccountNumber), "Account number already exists.");
    }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var c = await _db.Companies.Where(x => x.RecId == companyId.Value).Select(x => new { x.RecId, x.DataAreaId }).FirstOrDefaultAsync();
        return c is null ? null : (c.RecId, c.DataAreaId);
    }
}
