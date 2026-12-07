using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Core;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.UnitsManage)]
public sealed class UnitsController : Controller
{
    private readonly MiniErpDbContext _db;
    public UnitsController(MiniErpDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        var items = await _db.UnitsOfMeasure.OrderBy(x => x.Code)
            .Select(x => new UnitRowViewModel { RecId = x.RecId, Code = x.Code, Name = x.Name, IsActive = x.IsActive })
            .ToListAsync();
        return View(new UnitListViewModel { Items = items });
    }

    public IActionResult Create() => View("Edit", new UnitEditViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UnitEditViewModel model)
    {
        if (!ModelState.IsValid) return View("Edit", model);
        var code = model.Code.Trim().ToUpperInvariant();
        if (await _db.UnitsOfMeasure.AnyAsync(x => x.Code == code))
        {
            ModelState.AddModelError(nameof(model.Code), "A unit with this code already exists.");
            return View("Edit", model);
        }
        _db.UnitsOfMeasure.Add(new UnitOfMeasure(model.Code, model.Name, model.IsActive));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var unit = await _db.UnitsOfMeasure.FindAsync(id);
        if (unit is null) return NotFound();
        return View(new UnitEditViewModel { RecId = unit.RecId, Code = unit.Code, Name = unit.Name, IsActive = unit.IsActive });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, UnitEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var unit = await _db.UnitsOfMeasure.FindAsync(id);
        if (unit is null) return NotFound();
        unit.Update(unit.Code, model.Name, model.IsActive); // code is immutable
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
