using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Finance;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class GeneralJournalsController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    private readonly INumberSequenceService _numberSequences;

    public GeneralJournalsController(MiniErpDbContext db, ICompanyContextService companyContext, INumberSequenceService numberSequences)
    {
        _db = db; _companyContext = companyContext; _numberSequences = numberSequences;
    }

    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsRead)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var items = await _db.GeneralJournals.Where(x => x.CompanyId == companyId.Value).OrderByDescending(x => x.RecId)
            .Select(x => new GeneralJournalRowViewModel { RecId = x.RecId, JournalNumber = x.JournalNumber, JournalDate = x.JournalDate, Description = x.Description, Status = x.Status.ToString(), TotalDebit = x.Lines.Sum(l => l.DebitAmount), TotalCredit = x.Lines.Sum(l => l.CreditAmount) })
            .Take(200).ToListAsync();
        return View(new GeneralJournalListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsRead)]
    public async Task<IActionResult> Details(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var j = await _db.GeneralJournals.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (j is null) return NotFound();
        var accounts = await _db.MainAccounts.Where(a => a.CompanyId == companyId.Value).ToDictionaryAsync(a => a.RecId, a => a.AccountNumber + " - " + a.Name);
        return View(new GeneralJournalDetailsViewModel
        {
            RecId = j.RecId, JournalNumber = j.JournalNumber, JournalDate = j.JournalDate, Description = j.Description, Status = j.Status.ToString(), PostedAtUtc = j.PostedAtUtc, PostedBy = j.PostedBy,
            TotalDebit = j.TotalDebit, TotalCredit = j.TotalCredit,
            Lines = j.Lines.OrderBy(l => l.LineNumber).Select(l => new GeneralJournalLineRowViewModel { LineNumber = l.LineNumber, Account = accounts.TryGetValue(l.MainAccountId, out var n) ? n : l.MainAccountId.ToString(), DebitAmount = l.DebitAmount, CreditAmount = l.CreditAmount, Description = l.Description }).ToList()
        });
    }

    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsManage)]
    public async Task<IActionResult> Create()
    {
        var ctx = await ResolveCompanyAsync(); if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var model = new GeneralJournalEditViewModel();
        await PopulateAsync(model, ctx.Value.CompanyId);
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsManage)]
    public async Task<IActionResult> Create(GeneralJournalEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync(); if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        await ValidateAsync(model, ctx.Value.CompanyId);
        if (!ModelState.IsValid) { await PopulateAsync(model, ctx.Value.CompanyId); return View("Edit", model); }
        var number = await _numberSequences.NextAsync("JV");
        var j = new GeneralJournal(ctx.Value.CompanyId, ctx.Value.DataAreaId, number, model.JournalDate, model.Description);
        j.ReplaceLines(model.Lines.Select(l => (l.MainAccountId, l.DebitAmount, l.CreditAmount, l.Description)));
        _db.GeneralJournals.Add(j);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Journal {j.JournalNumber} created.";
        return RedirectToAction(nameof(Details), new { id = j.RecId });
    }

    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync(); if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var j = await _db.GeneralJournals.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (j is null) return NotFound();
        if (j.Status != JournalStatus.Draft) { TempData["Error"] = "Posted journals cannot be edited."; return RedirectToAction(nameof(Details), new { id }); }
        var model = new GeneralJournalEditViewModel { RecId = j.RecId, JournalNumber = j.JournalNumber, JournalDate = j.JournalDate, Description = j.Description, Status = j.Status.ToString(), Lines = j.Lines.OrderBy(l => l.LineNumber).Select(l => new GeneralJournalLineInputModel { MainAccountId = l.MainAccountId, DebitAmount = l.DebitAmount, CreditAmount = l.CreditAmount, Description = l.Description }).ToList() };
        await PopulateAsync(model, ctx.Value.CompanyId); return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsManage)]
    public async Task<IActionResult> Edit(long id, GeneralJournalEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync(); if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var j = await _db.GeneralJournals.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (j is null) return NotFound();
        if (j.Status != JournalStatus.Draft) { TempData["Error"] = "Posted journals cannot be edited."; return RedirectToAction(nameof(Details), new { id }); }
        await ValidateAsync(model, ctx.Value.CompanyId);
        if (!ModelState.IsValid) { model.RecId = id; model.JournalNumber = j.JournalNumber; await PopulateAsync(model, ctx.Value.CompanyId); return View(model); }
        j.UpdateHeader(model.JournalDate, model.Description);
        j.ReplaceLines(model.Lines.Select(l => (l.MainAccountId, l.DebitAmount, l.CreditAmount, l.Description)));
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Journal {j.JournalNumber} updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.GeneralJournalsPost)]
    public async Task<IActionResult> Post(long id)
    {
        var ctx = await ResolveCompanyAsync(); if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var j = await _db.GeneralJournals.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (j is null) return NotFound();
        try
        {
            j.MarkPosted(User.Identity?.Name);
            foreach (var line in j.Lines.OrderBy(l => l.LineNumber))
            {
                _db.LedgerEntries.Add(new LedgerEntry(ctx.Value.CompanyId, ctx.Value.DataAreaId, j.JournalDate, line.MainAccountId, line.DebitAmount, line.CreditAmount,
                    line.Description ?? j.Description, LedgerEntrySourceType.GeneralJournal, j.JournalNumber, j.RecId, j.Description));
            }
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Journal {j.JournalNumber} posted.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task ValidateAsync(GeneralJournalEditViewModel model, long companyId)
    {
        model.Lines = model.Lines.Where(l => l.MainAccountId > 0 && (l.DebitAmount > 0 || l.CreditAmount > 0)).ToList();
        if (model.Lines.Count < 2) ModelState.AddModelError(string.Empty, "At least two valid lines are required.");
        if (string.IsNullOrWhiteSpace(model.Description)) ModelState.AddModelError(nameof(model.Description), "Description is required.");
        foreach (var l in model.Lines)
        {
            if (l.DebitAmount > 0 && l.CreditAmount > 0) ModelState.AddModelError(string.Empty, "A line cannot have both debit and credit.");
            if (l.DebitAmount < 0 || l.CreditAmount < 0) ModelState.AddModelError(string.Empty, "Amounts cannot be negative.");
        }
        var totalDebit = model.Lines.Sum(x => x.DebitAmount);
        var totalCredit = model.Lines.Sum(x => x.CreditAmount);
        if (model.Lines.Count >= 2 && totalDebit != totalCredit) ModelState.AddModelError(string.Empty, "Total debits must equal total credits.");
        if (model.Lines.Count >= 2 && totalDebit <= 0) ModelState.AddModelError(string.Empty, "Journal total must be greater than zero.");
        var ids = model.Lines.Select(x => x.MainAccountId).Distinct().ToList();
        var valid = await _db.MainAccounts.CountAsync(a => a.CompanyId == companyId && a.IsActive && ids.Contains(a.RecId));
        if (ids.Count > 0 && valid != ids.Count) ModelState.AddModelError(string.Empty, "One or more accounts are invalid or inactive.");
    }

    private async Task PopulateAsync(GeneralJournalEditViewModel model, long companyId)
    {
        model.Accounts = await _db.MainAccounts.Where(a => a.CompanyId == companyId && a.IsActive).OrderBy(a => a.AccountNumber)
            .Select(a => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem(a.AccountNumber + " - " + a.Name, a.RecId.ToString(System.Globalization.CultureInfo.InvariantCulture))).ToListAsync();
        while (model.Lines.Count < 4) model.Lines.Add(new GeneralJournalLineInputModel());
    }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId; if (!companyId.HasValue) return null;
        var c = await _db.Companies.Where(x => x.RecId == companyId.Value).Select(x => new { x.RecId, x.DataAreaId }).FirstOrDefaultAsync();
        return c is null ? null : (c.RecId, c.DataAreaId);
    }
}
