using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Core;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.ProductCategoriesManage)]
public sealed class ProductCategoriesController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    public ProductCategoriesController(MiniErpDbContext db, ICompanyContextService companyContext)
    { _db = db; _companyContext = companyContext; }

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
        var items = await _db.ProductCategories.Where(x => x.CompanyId == companyId.Value).OrderBy(x => x.Code)
            .Select(x => new ProductCategoryRowViewModel { RecId = x.RecId, DataAreaId = x.DataAreaId, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync();
        return View(new ProductCategoryListViewModel { Items = items });
    }

    public IActionResult Create() => View("Edit", new ProductCategoryEditViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductCategoryEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!ModelState.IsValid) return View("Edit", model);
        var code = model.Code.Trim().ToUpperInvariant();
        if (await _db.ProductCategories.AnyAsync(x => x.CompanyId == ctx.Value.CompanyId && x.Code == code))
        { ModelState.AddModelError(nameof(model.Code), "A category with this code already exists in this company."); return View("Edit", model); }
        _db.ProductCategories.Add(new ProductCategory(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.Code, model.Name, model.Description));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        var entity = await _db.ProductCategories.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        return View(new ProductCategoryEditViewModel { RecId = entity.RecId, Code = entity.Code, Name = entity.Name, Description = entity.Description, IsActive = entity.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, ProductCategoryEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        if (!ModelState.IsValid) return View(model);
        var entity = await _db.ProductCategories.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        entity.Update(entity.Code, model.Name, model.Description, model.IsActive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
