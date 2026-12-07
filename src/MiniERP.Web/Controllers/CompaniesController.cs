using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.CompaniesManage)]
public sealed class CompaniesController : Controller
{
    private readonly MiniErpDbContext _db;

    public CompaniesController(MiniErpDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.Companies
            .OrderBy(x => x.DataAreaId)
            .Select(x => new CompanyRowViewModel
            {
                RecId = x.RecId,
                DataAreaId = x.DataAreaId,
                Name = x.Name,
                LegalName = x.LegalName,
                DefaultCurrencyCode = x.DefaultCurrencyCode,
                IsActive = x.IsActive
            }).ToListAsync();

        return View(new CompanyListViewModel { Companies = items });
    }

    public IActionResult Create() => View("Edit", new CompanyEditViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyEditViewModel model)
    {
        if (!ModelState.IsValid) return View("Edit", model);

        var normalized = model.DataAreaId.Trim().ToUpperInvariant();
        var exists = await _db.Companies.AnyAsync(x => x.DataAreaId == normalized);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.DataAreaId), "DataAreaId already exists.");
            return View("Edit", model);
        }

        var company = new Company(model.DataAreaId, model.Name, model.DefaultCurrencyCode, model.LegalName);
        if (!model.IsActive) company.Update(model.Name, model.DefaultCurrencyCode, model.LegalName, false);
        _db.Companies.Add(company);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var company = await _db.Companies.FindAsync(id);
        if (company is null) return NotFound();

        return View(new CompanyEditViewModel
        {
            RecId = company.RecId,
            DataAreaId = company.DataAreaId,
            Name = company.Name,
            LegalName = company.LegalName,
            DefaultCurrencyCode = company.DefaultCurrencyCode,
            IsActive = company.IsActive
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, CompanyEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);
        var company = await _db.Companies.FindAsync(id);
        if (company is null) return NotFound();

        // DataAreaId is treated as immutable identifier in this phase.
        company.Update(model.Name, model.DefaultCurrencyCode, model.LegalName, model.IsActive);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
