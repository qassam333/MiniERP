using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Identity;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.UsersManage)]
public sealed class UsersController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersController(
        MiniErpDbContext db,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _db = db;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IActionResult> Index()
    {
        var users = await _db.Users
            .OrderBy(x => x.Email)
            .ToListAsync();

        var roleMap = await _db.UserRoles
            .Join(_db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => new { ur.UserId, Role = r.Name })
            .ToListAsync();

        var companyMap = await _db.UserCompanies
            .Join(_db.Companies, uc => uc.CompanyId, c => c.RecId, (uc, c) => new { uc.UserId, c.DataAreaId })
            .ToListAsync();

        var rows = users.Select(u => new UserRowViewModel
        {
            Id = u.Id,
            Email = u.Email ?? u.UserName ?? string.Empty,
            DisplayName = u.DisplayName,
            IsActive = u.IsActive,
            Roles = roleMap.Where(x => x.UserId == u.Id).Select(x => x.Role!).OrderBy(x => x).ToList(),
            Companies = companyMap.Where(x => x.UserId == u.Id).Select(x => x.DataAreaId).OrderBy(x => x).ToList()
        }).ToList();

        return View(new UserListViewModel { Users = rows });
    }

    public async Task<IActionResult> Create()
    {
        var model = new UserEditViewModel { IsActive = true };
        await PopulateOptionsAsync(model);
        return View("Edit", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserEditViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password))
            ModelState.AddModelError(nameof(model.Password), "A password is required when creating a user.");

        if (!ModelState.IsValid)
        {
            await PopulateOptionsAsync(model);
            return View("Edit", model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            DisplayName = string.IsNullOrWhiteSpace(model.DisplayName) ? null : model.DisplayName.Trim(),
            IsActive = model.IsActive
        };

        var result = await _userManager.CreateAsync(user, model.Password!);
        if (!result.Succeeded)
        {
            AddErrors(result);
            await PopulateOptionsAsync(model);
            return View("Edit", model);
        }

        await ApplyAssignmentsAsync(user, model);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        var model = new UserEditViewModel
        {
            Id = user.Id,
            Email = user.Email ?? string.Empty,
            DisplayName = user.DisplayName,
            IsActive = user.IsActive,
            SelectedRoles = (await _userManager.GetRolesAsync(user)).ToList(),
            SelectedCompanyIds = await _db.UserCompanies
                .Where(x => x.UserId == user.Id)
                .Select(x => x.CompanyId)
                .ToListAsync()
        };

        await PopulateOptionsAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserEditViewModel model)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null) return NotFound();

        if (!ModelState.IsValid)
        {
            model.Id = id;
            await PopulateOptionsAsync(model);
            return View(model);
        }

        if (!string.Equals(user.Email, model.Email, StringComparison.OrdinalIgnoreCase))
        {
            var emailResult = await _userManager.SetEmailAsync(user, model.Email.Trim());
            if (!emailResult.Succeeded) AddErrors(emailResult);
            var nameResult = await _userManager.SetUserNameAsync(user, model.Email.Trim());
            if (!nameResult.Succeeded) AddErrors(nameResult);
        }

        user.DisplayName = string.IsNullOrWhiteSpace(model.DisplayName) ? null : model.DisplayName.Trim();
        user.IsActive = model.IsActive;

        if (!string.IsNullOrWhiteSpace(model.Password))
        {
            var token = await _userManager.GeneratePasswordResetTokenAsync(user);
            var passwordResult = await _userManager.ResetPasswordAsync(user, token, model.Password);
            if (!passwordResult.Succeeded) AddErrors(passwordResult);
        }

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded) AddErrors(updateResult);

        if (!ModelState.IsValid)
        {
            model.Id = id;
            await PopulateOptionsAsync(model);
            return View(model);
        }

        await ApplyAssignmentsAsync(user, model);
        return RedirectToAction(nameof(Index));
    }

    private async Task ApplyAssignmentsAsync(ApplicationUser user, UserEditViewModel model)
    {
        var currentRoles = await _userManager.GetRolesAsync(user);
        var desiredRoles = model.SelectedRoles
            .Where(r => !string.IsNullOrWhiteSpace(r))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var toAdd = desiredRoles.Except(currentRoles, StringComparer.OrdinalIgnoreCase);
        var toRemove = currentRoles.Except(desiredRoles, StringComparer.OrdinalIgnoreCase);

        foreach (var role in toAdd)
            if (await _roleManager.RoleExistsAsync(role))
                await _userManager.AddToRoleAsync(user, role);

        foreach (var role in toRemove)
            await _userManager.RemoveFromRoleAsync(user, role);

        var existing = await _db.UserCompanies.Where(x => x.UserId == user.Id).ToListAsync();
        var desiredCompanies = model.SelectedCompanyIds.Distinct().ToList();

        var remove = existing.Where(x => !desiredCompanies.Contains(x.CompanyId)).ToList();
        if (remove.Count > 0)
            _db.UserCompanies.RemoveRange(remove);

        var add = desiredCompanies
            .Where(idOfCompany => existing.All(x => x.CompanyId != idOfCompany))
            .Select(idOfCompany => new UserCompany(user.Id, idOfCompany))
            .ToList();
        if (add.Count > 0)
            _db.UserCompanies.AddRange(add);

        user.DefaultCompanyId = desiredCompanies.Count > 0
            ? desiredCompanies[0]
            : null;

        await _db.SaveChangesAsync();
        await _userManager.UpdateAsync(user);
    }

    private async Task PopulateOptionsAsync(UserEditViewModel model)
    {
        var roles = await _roleManager.Roles.OrderBy(x => x.Name).ToListAsync();
        var companies = await _db.Companies.OrderBy(x => x.DataAreaId).ToListAsync();

        model.AvailableRoles = roles.Select(r => new CheckboxOption
        {
            Value = r.Name ?? string.Empty,
            Label = r.Name ?? string.Empty,
            IsSelected = model.SelectedRoles.Contains(r.Name ?? string.Empty, StringComparer.OrdinalIgnoreCase)
        }).ToList();

        model.AvailableCompanies = companies.Select(c => new CheckboxOption
        {
            Value = c.RecId.ToString(CultureInfo.InvariantCulture),
            Label = $"{c.DataAreaId} - {c.Name}",
            IsSelected = model.SelectedCompanyIds.Contains(c.RecId)
        }).ToList();
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
}
