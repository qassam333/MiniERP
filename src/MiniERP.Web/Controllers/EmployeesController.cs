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
public sealed class EmployeesController : Controller
{
    private readonly MiniErpDbContext _db; private readonly ICompanyContextService _ctx;
    public EmployeesController(MiniErpDbContext db, ICompanyContextService ctx) { _db = db; _ctx = ctx; }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Index()
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var rows = await (from e in _db.Employees where e.CompanyId == cid.Value
                          join d in _db.Departments on e.DepartmentId equals d.RecId into dj from d in dj.DefaultIfEmpty()
                          join p in _db.Positions on e.PositionId equals p.RecId into pj from p in pj.DefaultIfEmpty()
                          orderby e.LastName, e.FirstName
                          select new EmployeeRowViewModel { RecId = e.RecId, EmployeeNumber = e.EmployeeNumber, FullName = e.FirstName + " " + e.LastName, Email = e.Email, Department = d != null ? d.Name : "-", Position = p != null ? p.Title : "-", IsActive = e.IsActive }).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Create() => View("Edit", await BuildModelAsync(new EmployeeEditViewModel { EmployeeNumber = "EMP-" + DateTime.UtcNow.ToString("HHmmss") }));

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeEditViewModel model)
    {
        var cid = _ctx.CompanyId; var da = _ctx.DataAreaId; if (!cid.HasValue || da is null) return RedirectToAction("Select", "Company");
        Validate(model);
        if (!ModelState.IsValid) return View("Edit", await BuildModelAsync(model));
        if (await _db.Employees.AnyAsync(x => x.CompanyId == cid.Value && x.EmployeeNumber == model.EmployeeNumber.Trim())) { ModelState.AddModelError(nameof(model.EmployeeNumber), "Employee number already exists."); return View("Edit", await BuildModelAsync(model)); }
        var emp = new Employee(cid.Value, da, model.EmployeeNumber, model.FirstName, model.LastName, model.Email);
        emp.Update(model.FirstName, model.LastName, model.Email, model.DepartmentId, model.PositionId, model.HireDate, model.IsActive);
        _db.Employees.Add(emp); await _db.SaveChangesAsync();
        TempData["Success"] = "Employee created."; return RedirectToAction(nameof(Index));
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var e = await _db.Employees.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (e is null) return NotFound();
        return View(await BuildModelAsync(new EmployeeEditViewModel { RecId = e.RecId, EmployeeNumber = e.EmployeeNumber, FirstName = e.FirstName, LastName = e.LastName, Email = e.Email, DepartmentId = e.DepartmentId, PositionId = e.PositionId, HireDate = e.HireDate, IsActive = e.IsActive }));
    }

    [Authorize(Policy = "Permission:" + Permissions.HrManage)]
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, EmployeeEditViewModel model)
    {
        var cid = _ctx.CompanyId; if (!cid.HasValue) return RedirectToAction("Select", "Company");
        var e = await _db.Employees.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == cid.Value); if (e is null) return NotFound();
        Validate(model);
        if (!ModelState.IsValid) { model.RecId = id; return View(await BuildModelAsync(model)); }
        e.Update(model.FirstName, model.LastName, model.Email, model.DepartmentId, model.PositionId, model.HireDate, model.IsActive);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Employee updated."; return RedirectToAction(nameof(Index));
    }

    private void Validate(EmployeeEditViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.EmployeeNumber)) ModelState.AddModelError(nameof(model.EmployeeNumber), "Employee number is required.");
        if (string.IsNullOrWhiteSpace(model.FirstName)) ModelState.AddModelError(nameof(model.FirstName), "First name is required.");
        if (string.IsNullOrWhiteSpace(model.LastName)) ModelState.AddModelError(nameof(model.LastName), "Last name is required.");
    }

    private async Task<EmployeeEditViewModel> BuildModelAsync(EmployeeEditViewModel model)
    {
        var cid = _ctx.CompanyId ?? 0;
        model.Departments = await _db.Departments.Where(x => x.CompanyId == cid && x.IsActive).OrderBy(x => x.Name).Select(x => new SelectListItem(x.Name, x.RecId.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToListAsync();
        model.Positions = await _db.Positions.Where(x => x.CompanyId == cid && x.IsActive).OrderBy(x => x.Title).Select(x => new SelectListItem(x.Title, x.RecId.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToListAsync();
        return model;
    }
}
