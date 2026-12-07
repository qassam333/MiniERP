using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Core;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize(Policy = "Permission:" + Permissions.CurrenciesManage)]
public sealed class CurrenciesController : Controller
{
    private readonly MiniErpDbContext _db;

    public CurrenciesController(MiniErpDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var items = await _db.Currencies
            .OrderBy(x => x.Code)
            .Select(x => new CurrencyRowViewModel
            {
                RecId = x.RecId,
                Code = x.Code,
                Name = x.Name,
                Symbol = x.Symbol,
                DecimalPlaces = x.DecimalPlaces,
                IsActive = x.IsActive,
                IsBaseCurrency = x.IsBaseCurrency
            }).ToListAsync();

        return View(new CurrencyListViewModel { Currencies = items });
    }

    public IActionResult Create() => View("Edit", new CurrencyEditViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CurrencyEditViewModel model)
    {
        if (!ModelState.IsValid) return View("Edit", model);

        var code = model.Code.Trim().ToUpperInvariant();
        if (await _db.Currencies.AnyAsync(x => x.Code == code))
        {
            ModelState.AddModelError(nameof(model.Code), "A currency with this code already exists.");
            return View("Edit", model);
        }

        if (model.IsBaseCurrency)
            await ClearOtherBaseCurrenciesAsync(null);

        var currency = new Currency(code, model.Name, model.Symbol, model.DecimalPlaces, model.IsActive, model.IsBaseCurrency);
        _db.Currencies.Add(currency);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(long id)
    {
        var currency = await _db.Currencies.FindAsync(id);
        if (currency is null) return NotFound();

        return View(new CurrencyEditViewModel
        {
            RecId = currency.RecId,
            Code = currency.Code,
            Name = currency.Name,
            Symbol = currency.Symbol,
            DecimalPlaces = currency.DecimalPlaces,
            IsActive = currency.IsActive,
            IsBaseCurrency = currency.IsBaseCurrency
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(long id, CurrencyEditViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var currency = await _db.Currencies.FindAsync(id);
        if (currency is null) return NotFound();

        if (model.IsBaseCurrency)
            await ClearOtherBaseCurrenciesAsync(currency.RecId);

        currency.Update(currency.Code, model.Name, model.Symbol, model.DecimalPlaces, model.IsActive, model.IsBaseCurrency);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task ClearOtherBaseCurrenciesAsync(long? exceptRecId)
    {
        var others = await _db.Currencies
            .Where(x => x.IsBaseCurrency && (!exceptRecId.HasValue || x.RecId != exceptRecId.Value))
            .ToListAsync();

        foreach (var other in others)
            other.SetBaseCurrency(false);
    }
}
