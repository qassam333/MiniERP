using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.HR;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class PositionsController : Controller
{
    private readonly MiniErpDbContext _db; private readonly ICompanyContextService _ctx;
    public PositionsController(MiniErpDbContext db, ICompanyContextService ctx) { _db = db; _ctx = ctx; }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Index()
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var rows = await (from p in _db.Positions where p.CompanyId == cid.Value
                          join d in _db.Departments on p.DepartmentId equals d.RecId into gj from d in gj.DefaultIfEmpty()
                          orderby p.Title
                          select new PositionRowViewModel { RecId = p.RecId, Title = p.Title, Department = d != null ? d.Name : "-", IsActive = p.IsActive }).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Create() => View("Edit", await BuildModelAsync(new PositionEditViewModel()));

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PositionEditViewModel model)
    {
        var cid = _ctx.CompanyId; var da = _ctx.DataAreaId; if (!cid.HasValue || da is null) return RedirectToAction("Select", "Company");
        if (string.IsNullOrWhiteSpace(model.Title)) ModelState.AddModelError(nameof(model.Title), "Title is required.");
        if (!ModelState.IsValid) return View("Edit", await BuildModelAsync(model));
        _db.Positions.Add(new Position(cid.Value, da, model.Title, model.DepartmentId)); await _db.SaveChangesAsync();
        TempData["Success"] = "Position created."; return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var p = await _db.Positions.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (p is null) return NotFound();
        return View(await BuildModelAsync(new PositionEditViewModel { RecId = p.RecId, Title = p.Title, DepartmentId = p.DepartmentId, IsActive = p.IsActive }));
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, PositionEditViewModel model)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var p = await _db.Positions.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (p is null) return NotFound();
        if (string.IsNullOrWhiteSpace(model.Title)) ModelState.AddModelError(nameof(model.Title), "Title is required.");
        if (!ModelState.IsValid) { model.RecId = id; return View(await BuildModelAsync(model)); }
        p.Update(model.Title, model.DepartmentId, model.IsActive); await _db.SaveChangesAsync();
        TempData["Success"] = "Position updated."; return RedirectToAction(nameof(Index));
    }

    private async Task<PositionEditViewModel> BuildModelAsync(PositionEditViewModel model)
    {
        var cid = _ctx.CompanyId ?? 0;
        model.Departments = await _db.Departments.Where(x => x.CompanyId == cid && x.IsActive).OrderBy(x => x.Name)
            .Select(x => new SelectListItem(x.Name, x.RecId.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToListAsync();
        return model;
    }
}
