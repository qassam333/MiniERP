using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Core;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.CustomersManage)]
public sealed class CustomersController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    public CustomersController(MiniErpDbContext db, ICompanyContextService companyContext) { _db = db; _companyContext = companyContext; }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var company = await _db.Companies.Where(c => c.RecId == companyId.Value).Select(c => new { c.RecId, c.DataAreaId }).FirstOrDefaultAsync();
        return company is null ? null : (company.RecId, company.DataAreaId);
    }

    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var items = await _db.Customers.Where(x => x.CompanyId == companyId.Value).OrderBy(x => x.AccountNumber)
            .Select(x => new CustomerRowViewModel { RecId = x.RecId, AccountNumber = x.AccountNumber, Name = x.Name, Email = x.Email, Phone = x.Phone, IsActive = x.IsActive })
            .ToListAsync();
        return View(new CustomerListViewModel { Items = items });
    }

    public IActionResult Create() => View("Edit", new CustomerEditViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CustomerEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!ModelState.IsValid) return View("Edit", model);
        var number = model.AccountNumber.Trim().ToUpperInvariant();
        if (await _db.Customers.AnyAsync(x => x.CompanyId == ctx.Value.CompanyId && x.AccountNumber == number))
        { ModelState.AddModelError(nameof(model.AccountNumber), "A customer with this account number already exists in this company."); return View("Edit", model); }
        var entity = new Customer(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.AccountNumber, model.Name);
        entity.Update(model.AccountNumber, model.Name, model.ContactName, model.Email, model.Phone, model.CurrencyCode, model.PaymentTermsDays, model.CreditLimit, model.IsActive);
        _db.Customers.Add(entity);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        var entity = await _db.Customers.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        return View(new CustomerEditViewModel { RecId = entity.RecId, AccountNumber = entity.AccountNumber, Name = entity.Name, ContactName = entity.ContactName, Email = entity.Email, Phone = entity.Phone, CurrencyCode = entity.CurrencyCode, PaymentTermsDays = entity.PaymentTermsDays, CreditLimit = entity.CreditLimit, IsActive = entity.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, CustomerEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        if (!ModelState.IsValid) return View(model);
        var entity = await _db.Customers.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        entity.Update(entity.AccountNumber, model.Name, model.ContactName, model.Email, model.Phone, model.CurrencyCode, model.PaymentTermsDays, model.CreditLimit, model.IsActive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
