using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.SettingsManage)]
public sealed class SettingsController : Controller
{
    private readonly MiniErpDbContext _db;

    public SettingsController(MiniErpDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.ApplicationSettings
            .OrderBy(x => x.Key)
            .Select(x => new SettingRowViewModel
            {
                Key = x.Key,
                Value = x.IsSensitive ? "********" : x.Value,
                Description = x.Description,
                IsSensitive = x.IsSensitive
            }).ToListAsync();

        return View(new SettingListViewModel { Settings = items });
    }

    public IActionResult Create() => View("Edit", new SettingEditViewModel { IsNew = true });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SettingEditViewModel model)
    {
        model.IsNew = true;
        if (!ModelState.IsValid) return View("Edit", model);

        var key = model.Key.Trim();
        if (await _db.ApplicationSettings.AnyAsync(x => x.Key == key))
        {
            ModelState.AddModelError(nameof(model.Key), "A setting with this key already exists.");
            return View("Edit", model);
        }

        _db.ApplicationSettings.Add(new ApplicationSetting(key, model.Value, model.Description, model.IsSensitive));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string key)
    {
        var setting = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.Key == key);
        if (setting is null) return NotFound();

        return View(new SettingEditViewModel
        {
            IsNew = false,
            Key = setting.Key,
            Value = setting.Value,
            Description = setting.Description,
            IsSensitive = setting.IsSensitive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string key, SettingEditViewModel model)
    {
        model.IsNew = false;
        model.Key = key;
        if (!ModelState.IsValid) return View("Edit", model);

        var setting = await _db.ApplicationSettings.FirstOrDefaultAsync(x => x.Key == key);
        if (setting is null) return NotFound();

        setting.Update(model.Value, model.Description, model.IsSensitive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
