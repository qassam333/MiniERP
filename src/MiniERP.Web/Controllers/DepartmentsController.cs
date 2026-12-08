using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.HR;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class DepartmentsController : Controller
{
    private readonly MiniErpDbContext _db; private readonly ICompanyContextService _ctx;
    public DepartmentsController(MiniErpDbContext db, ICompanyContextService ctx) { _db = db; _ctx = ctx; }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Index()
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var rows = await _db.Departments.Where(x => x.CompanyId == cid.Value).OrderBy(x => x.Name)
            .Select(x => new DepartmentRowViewModel { RecId = x.RecId, Name = x.Name, Code = x.Code, IsActive = x.IsActive }).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public IActionResult Create() => View("Edit", new DepartmentEditViewModel());

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DepartmentEditViewModel model)
    {
        var cid = _ctx.CompanyId; var da = _ctx.DataAreaId; if (!cid.HasValue || da is null) return RedirectToAction("Select", "Company");
        if (string.IsNullOrWhiteSpace(model.Name)) ModelState.AddModelError(nameof(model.Name), "Name is required.");
        if (!ModelState.IsValid) return View("Edit", model);
        _db.Departments.Add(new Department(cid.Value, da, model.Name, model.Code));
        await _db.SaveChangesAsync();
        TempData["Success"] = "Department created.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var d = await _db.Departments.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value);
        if (d is null) return NotFound();
        return View(new DepartmentEditViewModel { RecId = d.RecId, Name = d.Name, Code = d.Code, IsActive = d.IsActive });
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, DepartmentEditViewModel model)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var d = await _db.Departments.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value);
        if (d is null) return NotFound();
        if (string.IsNullOrWhiteSpace(model.Name)) ModelState.AddModelError(nameof(model.Name), "Name is required.");
        if (!ModelState.IsValid) { model.RecId = id; return View(model); }
        d.Update(model.Name, model.Code, model.IsActive);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Department updated.";
        return RedirectToAction(nameof(Index));
    }
}
