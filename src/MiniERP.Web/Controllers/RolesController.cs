using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.RolesManage)]
public sealed class RolesController : Controller
{
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly MiniErpDbContext _db;

    public RolesController(RoleManager<IdentityRole> roleManager, MiniErpDbContext db)
    {
        _roleManager = roleManager;
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var roles = await _roleManager.Roles.OrderBy(x => x.Name).ToListAsync();
        var userCounts = await _db.UserRoles
            .GroupBy(x => x.RoleId)
            .Select(g => new { RoleId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.RoleId, x => x.Count);

        var rows = new List<RoleRowViewModel>();
        foreach (var role in roles)
        {
            var claims = await _roleManager.GetClaimsAsync(role);
            rows.Add(new RoleRowViewModel
            {
                Id = role.Id,
                Name = role.Name ?? string.Empty,
                UserCount = userCounts.TryGetValue(role.Id, out var count) ? count : 0,
                PermissionCount = claims.Count(c => c.Type == Permissions.ClaimType),
                IsSystemRole = string.Equals(role.Name, AppRoles.Administrator, StringComparison.OrdinalIgnoreCase)
            });
        }

        return View(new RoleListViewModel { Roles = rows });
    }

    public IActionResult Create()
    {
        var model = new RoleEditViewModel();
        PopulatePermissions(model);
        return View("Edit", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RoleEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            PopulatePermissions(model);
            return View("Edit", model);
        }

        var name = model.Name.Trim();
        if (await _roleManager.RoleExistsAsync(name))
        {
            ModelState.AddModelError(nameof(model.Name), "A role with this name already exists.");
            PopulatePermissions(model);
            return View("Edit", model);
        }

        var role = new IdentityRole(name);
        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            AddErrors(result);
            PopulatePermissions(model);
            return View("Edit", model);
        }

        await ApplyPermissionsAsync(role, model.SelectedPermissions);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

        var claims = await _roleManager.GetClaimsAsync(role);
        var model = new RoleEditViewModel
        {
            Id = role.Id,
            Name = role.Name ?? string.Empty,
            IsSystemRole = string.Equals(role.Name, AppRoles.Administrator, StringComparison.OrdinalIgnoreCase),
            SelectedPermissions = claims
                .Where(c => c.Type == Permissions.ClaimType)
                .Select(c => c.Value)
                .ToList()
        };

        PopulatePermissions(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, RoleEditViewModel model)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.Id = id;
            model.IsSystemRole = string.Equals(role.Name, AppRoles.Administrator, StringComparison.OrdinalIgnoreCase);
            PopulatePermissions(model);
            return View(model);
        }

        if (!string.Equals(role.Name, model.Name?.Trim(), StringComparison.Ordinal))
        {
            if (string.Equals(role.Name, AppRoles.Administrator, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(model.Name), "The Administrator role cannot be renamed.");
                model.Id = id;
                model.IsSystemRole = true;
                PopulatePermissions(model);
                return View(model);
            }

            role.Name = model.Name?.Trim();
            var rename = await _roleManager.UpdateAsync(role);
            if (!rename.Succeeded) AddErrors(rename);
        }

        await ApplyPermissionsAsync(role, model.SelectedPermissions);

        if (!ModelState.IsValid)
        {
            model.Id = id;
            PopulatePermissions(model);
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        var role = await _roleManager.FindByIdAsync(id);
        if (role is null) return NotFound();

        if (string.Equals(role.Name, AppRoles.Administrator, StringComparison.OrdinalIgnoreCase))
        {
            TempData["Error"] = "The Administrator role cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _roleManager.DeleteAsync(role);
        if (!result.Succeeded)
            TempData["Error"] = string.Join("; ", result.Errors.Select(e => e.Description));

        return RedirectToAction(nameof(Index));
    }

    private async Task ApplyPermissionsAsync(IdentityRole role, IEnumerable<string> selected)
    {
        var desired = selected
            .Where(p => Permissions.All.Any(x => x.Value == p))
            .Distinct()
            .ToHashSet(StringComparer.Ordinal);

        var current = (await _roleManager.GetClaimsAsync(role))
            .Where(c => c.Type == Permissions.ClaimType)
            .ToList();

        foreach (var claim in current.Where(c => !desired.Contains(c.Value)))
            await _roleManager.RemoveClaimAsync(role, claim);

        foreach (var permission in desired.Except(current.Select(c => c.Value)))
            await _roleManager.AddClaimAsync(role, new System.Security.Claims.Claim(Permissions.ClaimType, permission));
    }

    private static void PopulatePermissions(RoleEditViewModel model)
    {
        model.AvailablePermissions = Permissions.All.Select(p => new CheckboxOption
        {
            Value = p.Value,
            Label = p.DisplayName,
            IsSelected = model.SelectedPermissions.Contains(p.Value)
        }).ToList();
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
