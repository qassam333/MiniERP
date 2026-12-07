using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Core;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.ProductsManage)]
public sealed class ProductsController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    public ProductsController(MiniErpDbContext db, ICompanyContextService companyContext)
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
        var items = await _db.Products.Where(x => x.CompanyId == companyId.Value)
            .OrderBy(x => x.ProductNumber)
            .Select(p => new ProductRowViewModel
            {
                RecId = p.RecId,
                ProductNumber = p.ProductNumber,
                Name = p.Name,
                ProductType = p.ProductType.ToString(),
                CategoryName = _db.ProductCategories.Where(c => c.RecId == p.CategoryId).Select(c => c.Name).FirstOrDefault(),
                UnitCode = _db.UnitsOfMeasure.Where(u => u.RecId == p.UnitOfMeasureId).Select(u => u.Code).FirstOrDefault() ?? "",
                IsActive = p.IsActive
            }).ToListAsync();
        return View(new ProductListViewModel { Items = items });
    }

    public async Task<IActionResult> Create()
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var model = new ProductEditViewModel();
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId, null))
        { await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View("Edit", model); }

        var product = new Product(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.ProductNumber, model.Name, model.UnitOfMeasureId, model.ProductType);
        product.Update(model.ProductNumber, model.Name, model.Description, model.CategoryId, model.UnitOfMeasureId, model.DefaultCurrencyCode, model.BaseSalesPrice, model.BasePurchasePrice, model.IsActive);
        _db.Products.Add(product);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        var entity = await _db.Products.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        var model = new ProductEditViewModel
        {
            RecId = entity.RecId, ProductNumber = entity.ProductNumber, Name = entity.Name, Description = entity.Description,
            ProductType = entity.ProductType, CategoryId = entity.CategoryId, UnitOfMeasureId = entity.UnitOfMeasureId,
            DefaultCurrencyCode = entity.DefaultCurrencyCode, BaseSalesPrice = entity.BaseSalesPrice, BasePurchasePrice = entity.BasePurchasePrice, IsActive = entity.IsActive
        };
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, ProductEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId, id))
        { await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View(model); }

        var entity = await _db.Products.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        entity.Update(entity.ProductNumber, model.Name, model.Description, model.CategoryId, model.UnitOfMeasureId, model.DefaultCurrencyCode, model.BaseSalesPrice, model.BasePurchasePrice, model.IsActive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ValidateModelAsync(ProductEditViewModel model, long companyId, long? editingId)
    {
        if (!ModelState.IsValid) return false;
        var number = model.ProductNumber.Trim().ToUpperInvariant();
        var duplicate = await _db.Products.AnyAsync(x => x.CompanyId == companyId && x.ProductNumber == number && (!editingId.HasValue || x.RecId != editingId.Value));
        if (duplicate) { ModelState.AddModelError(nameof(model.ProductNumber), "A product with this number already exists in this company."); return false; }
        if (!await _db.UnitsOfMeasure.AnyAsync(x => x.RecId == model.UnitOfMeasureId && x.IsActive)) { ModelState.AddModelError(nameof(model.UnitOfMeasureId), "Select a valid active unit of measure."); return false; }
        if (model.CategoryId.HasValue && !await _db.ProductCategories.AnyAsync(x => x.RecId == model.CategoryId.Value && x.CompanyId == companyId && x.IsActive)) { ModelState.AddModelError(nameof(model.CategoryId), "Select a valid active category for this company."); return false; }
        return true;
    }

    private async Task PopulateOptionsAsync(ProductEditViewModel model, long companyId)
    {
        model.UnitOptions = await _db.UnitsOfMeasure.Where(x => x.IsActive).OrderBy(x => x.Code).Select(x => new SelectOption(x.RecId, x.Code + " - " + x.Name)).ToListAsync();
        model.CategoryOptions = await _db.ProductCategories.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.Code).Select(x => new SelectOption(x.RecId, x.Code + " - " + x.Name)).ToListAsync();
    }
}
