using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.WarehousesManage)]
public sealed class WarehousesController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    public WarehousesController(MiniErpDbContext db, ICompanyContextService companyContext) { _db = db; _companyContext = companyContext; }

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
        var items = await _db.Warehouses.Where(x => x.CompanyId == companyId.Value).OrderBy(x => x.WarehouseCode)
            .Select(x => new WarehouseRowViewModel { RecId = x.RecId, WarehouseCode = x.WarehouseCode, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync();
        return View(new WarehouseListViewModel { Items = items });
    }

    public IActionResult Create() => View("Edit", new WarehouseEditViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(WarehouseEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!ModelState.IsValid) return View("Edit", model);
        var code = model.WarehouseCode.Trim().ToUpperInvariant();
        if (await _db.Warehouses.AnyAsync(x => x.CompanyId == ctx.Value.CompanyId && x.WarehouseCode == code))
        { ModelState.AddModelError(nameof(model.WarehouseCode), "A warehouse with this code already exists in this company."); return View("Edit", model); }
        _db.Warehouses.Add(new Warehouse(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.WarehouseCode, model.Name));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        var entity = await _db.Warehouses.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        return View(new WarehouseEditViewModel { RecId = entity.RecId, WarehouseCode = entity.WarehouseCode, Name = entity.Name, IsActive = entity.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, WarehouseEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        if (!ModelState.IsValid) return View(model);
        var entity = await _db.Warehouses.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        entity.Update(entity.WarehouseCode, model.Name, model.IsActive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
