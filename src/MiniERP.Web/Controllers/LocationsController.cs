using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.LocationsManage)]
public sealed class LocationsController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    public LocationsController(MiniErpDbContext db, ICompanyContextService companyContext) { _db = db; _companyContext = companyContext; }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var company = await _db.Companies.Where(c => c.RecId == companyId.Value).Select(c => new { c.RecId, c.DataAreaId }).FirstOrDefaultAsync();
        return company is null ? null : (company.RecId, company.DataAreaId);
    }

    public async Task<IActionResult> Index(long? warehouseId)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var warehouses = await _db.Warehouses.Where(x => x.CompanyId == companyId.Value && x.IsActive)
            .OrderBy(x => x.WarehouseCode).Select(x => new SelectOption(x.RecId, x.WarehouseCode + " - " + x.Name)).ToListAsync();

        var query = _db.Locations.Where(x => x.CompanyId == companyId.Value);
        if (warehouseId.HasValue) query = query.Where(x => x.WarehouseId == warehouseId.Value);

        var items = await query.OrderBy(x => x.LocationCode)
            .Select(x => new LocationRowViewModel
            {
                RecId = x.RecId,
                WarehouseCode = _db.Warehouses.Where(w => w.RecId == x.WarehouseId).Select(w => w.WarehouseCode).FirstOrDefault() ?? "",
                LocationCode = x.LocationCode,
                Name = x.Name,
                IsActive = x.IsActive
            }).ToListAsync();

        return View(new LocationListViewModel { WarehouseId = warehouseId, Items = items, Warehouses = warehouses });
    }

    public async Task<IActionResult> Create(long? warehouseId)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var model = new LocationEditViewModel { WarehouseId = warehouseId ?? 0 };
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(LocationEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId, null))
        { await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View("Edit", model); }
        _db.Locations.Add(new Location(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.WarehouseId, model.LocationCode, model.Name));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { warehouseId = model.WarehouseId });
    }

    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        var entity = await _db.Locations.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        var model = new LocationEditViewModel { RecId = entity.RecId, WarehouseId = entity.WarehouseId, LocationCode = entity.LocationCode, Name = entity.Name, IsActive = entity.IsActive };
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, LocationEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) return RedirectToAction("Select", "Company");
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId, id))
        { await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View(model); }
        var entity = await _db.Locations.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (entity is null) return NotFound();
        entity.Update(entity.LocationCode, model.Name, model.IsActive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index), new { warehouseId = entity.WarehouseId });
    }

    private async Task<bool> ValidateModelAsync(LocationEditViewModel model, long companyId, long? editingId)
    {
        if (!ModelState.IsValid) return false;
        if (!await _db.Warehouses.AnyAsync(x => x.RecId == model.WarehouseId && x.CompanyId == companyId && x.IsActive))
        { ModelState.AddModelError(nameof(model.WarehouseId), "Select a valid active warehouse for this company."); return false; }
        var code = model.LocationCode.Trim().ToUpperInvariant();
        var duplicate = await _db.Locations.AnyAsync(x => x.CompanyId == companyId && x.WarehouseId == model.WarehouseId && x.LocationCode == code && (!editingId.HasValue || x.RecId != editingId.Value));
        if (duplicate) { ModelState.AddModelError(nameof(model.LocationCode), "A location with this code already exists in the selected warehouse."); return false; }
        return true;
    }

    private async Task PopulateOptionsAsync(LocationEditViewModel model, long companyId)
    {
        model.Warehouses = await _db.Warehouses.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.WarehouseCode)
            .Select(x => new SelectOption(x.RecId, x.WarehouseCode + " - " + x.Name)).ToListAsync();
    }
}
