using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.NumberSequencesManage)]
public sealed class NumberSequencesController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;

    public NumberSequencesController(MiniErpDbContext db, ICompanyContextService companyContext)
    {
        _db = db;
        _companyContext = companyContext;
    }

    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue)
        {
            TempData["Error"] = "Select a company first.";
            return RedirectToAction("Select", "Company");
        }

        var items = await _db.NumberSequences
            .Where(x => x.CompanyId == companyId.Value)
            .OrderBy(x => x.SequenceCode)
            .Select(x => new NumberSequenceRowViewModel
            {
                RecId = x.RecId,
                DataAreaId = x.DataAreaId,
                SequenceCode = x.SequenceCode,
                Prefix = x.Prefix,
                NextNumber = x.NextNumber,
                NumberPadding = x.NumberPadding
            }).ToListAsync();

        return View(new NumberSequenceListViewModel { Items = items });
    }

    public IActionResult Create() => View("Edit", new NumberSequenceEditViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(NumberSequenceEditViewModel model)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return RedirectToAction("Select", "Company");
        if (!ModelState.IsValid) return View("Edit", model);

        var company = await _db.Companies.FindAsync(companyId.Value);
        if (company is null) return BadRequest("Active company not found.");

        var code = model.SequenceCode.Trim().ToUpperInvariant();
        var exists = await _db.NumberSequences.AnyAsync(x => x.CompanyId == companyId.Value && x.SequenceCode == code);
        if (exists)
        {
            ModelState.AddModelError(nameof(model.SequenceCode), "Sequence code already exists for this company.");
            return View("Edit", model);
        }

        _db.NumberSequences.Add(new NumberSequence(company.RecId, company.DataAreaId, code, model.Prefix, model.NextNumber, model.NumberPadding));
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}
