using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Common.Security;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class InventoryController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    private readonly IInventoryService _inventory;

    public InventoryController(MiniErpDbContext db, ICompanyContextService companyContext, IInventoryService inventory)
    {
        _db = db;
        _companyContext = companyContext;
        _inventory = inventory;
    }

    [Authorize(Policy = "Permission:" + Permissions.InventoryOnHandView)]
    public async Task<IActionResult> OnHand()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await (from oh in _db.InventoryOnHands
                           join p in _db.Products on oh.ProductId equals p.RecId
                           join w in _db.Warehouses on oh.WarehouseId equals w.RecId
                           where oh.CompanyId == companyId.Value
                           orderby p.ProductNumber, w.WarehouseCode
                           select new InventoryOnHandRowViewModel
                           {
                               Product = p.ProductNumber + " - " + p.Name,
                               Warehouse = w.WarehouseCode + " - " + w.Name,
                               OnHandQuantity = oh.OnHandQuantity,
                               ReservedQuantity = oh.ReservedQuantity,
                               AvailableQuantity = oh.OnHandQuantity - oh.ReservedQuantity
                           }).ToListAsync();

        return View(new InventoryOnHandListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.InventoryTransactionsView)]
    public async Task<IActionResult> Transactions()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await (from t in _db.InventoryTransactions
                           join p in _db.Products on t.ProductId equals p.RecId
                           join w in _db.Warehouses on t.WarehouseId equals w.RecId
                           where t.CompanyId == companyId.Value
                           orderby t.TransactionDate descending, t.RecId descending
                           select new InventoryTransactionRowViewModel
                           {
                               TransactionDate = t.TransactionDate,
                               Type = t.TransactionType.ToString(),
                               Product = p.ProductNumber + " - " + p.Name,
                               Warehouse = w.WarehouseCode + " - " + w.Name,
                               Quantity = t.Quantity,
                               ReferenceType = t.ReferenceType,
                               ReferenceNumber = t.ReferenceNumber,
                               Notes = t.Notes
                           }).Take(500).ToListAsync();

        return View(new InventoryTransactionListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.InventoryAdjustmentsManage)]
    public async Task<IActionResult> Adjust()
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var model = new InventoryAdjustmentViewModel { ProductOptions = await ProductOptions(ctx.Value.CompanyId), WarehouseOptions = await WarehouseOptions(ctx.Value.CompanyId) };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.InventoryAdjustmentsManage)]
    public async Task<IActionResult> Adjust(InventoryAdjustmentViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        model.ProductOptions = await ProductOptions(ctx.Value.CompanyId);
        model.WarehouseOptions = await WarehouseOptions(ctx.Value.CompanyId);
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _inventory.AdjustAsync(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.ProductId, model.WarehouseId, model.DeltaQuantity, model.Reason, model.ReferenceNumber);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Inventory adjustment posted.";
            return RedirectToAction(nameof(OnHand));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Authorize(Policy = "Permission:" + Permissions.InventoryTransfersManage)]
    public async Task<IActionResult> Transfer()
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        return View(new InventoryTransferViewModel
        {
            ProductOptions = await ProductOptions(ctx.Value.CompanyId),
            WarehouseOptions = await WarehouseOptions(ctx.Value.CompanyId)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.InventoryTransfersManage)]
    public async Task<IActionResult> Transfer(InventoryTransferViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        model.ProductOptions = await ProductOptions(ctx.Value.CompanyId);
        model.WarehouseOptions = await WarehouseOptions(ctx.Value.CompanyId);
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _inventory.TransferAsync(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.ProductId, model.FromWarehouseId, model.ToWarehouseId, model.Quantity, model.ReferenceNumber, model.Notes);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Inventory transfer posted.";
            return RedirectToAction(nameof(OnHand));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    [Authorize(Policy = "Permission:" + Permissions.InventoryReservationsManage)]
    public async Task<IActionResult> Reservations()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await (from r in _db.InventoryReservations
                           join p in _db.Products on r.ProductId equals p.RecId
                           join w in _db.Warehouses on r.WarehouseId equals w.RecId
                           where r.CompanyId == companyId.Value
                           orderby r.RecId descending
                           select new InventoryReservationRowViewModel
                           {
                               RecId = r.RecId,
                               Product = p.ProductNumber + " - " + p.Name,
                               Warehouse = w.WarehouseCode + " - " + w.Name,
                               Quantity = r.Quantity,
                               ReferenceType = r.ReferenceType,
                               ReferenceId = r.ReferenceId,
                               Status = r.Status.ToString()
                           }).Take(500).ToListAsync();

        return View(new InventoryReservationListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.InventoryReservationsManage)]
    public async Task<IActionResult> Reserve()
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        return View(new InventoryReserveViewModel
        {
            ProductOptions = await ProductOptions(ctx.Value.CompanyId),
            WarehouseOptions = await WarehouseOptions(ctx.Value.CompanyId)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.InventoryReservationsManage)]
    public async Task<IActionResult> Reserve(InventoryReserveViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        model.ProductOptions = await ProductOptions(ctx.Value.CompanyId);
        model.WarehouseOptions = await WarehouseOptions(ctx.Value.CompanyId);
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _inventory.ReserveAsync(ctx.Value.CompanyId, ctx.Value.DataAreaId, model.ProductId, model.WarehouseId, model.Quantity, model.ReferenceType, model.ReferenceId, null);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Inventory reserved.";
            return RedirectToAction(nameof(Reservations));
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
    }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var company = await _db.Companies.Where(c => c.RecId == companyId.Value).Select(c => new { c.RecId, c.DataAreaId }).FirstOrDefaultAsync();
        return company is null ? null : (company.RecId, company.DataAreaId);
    }

    private async Task<IReadOnlyList<SelectOption>> ProductOptions(long companyId)
        => await _db.Products.Where(p => p.CompanyId == companyId && p.IsActive).OrderBy(p => p.ProductNumber)
            .Select(p => new SelectOption(p.RecId, p.ProductNumber + " - " + p.Name)).ToListAsync();

    private async Task<IReadOnlyList<SelectOption>> WarehouseOptions(long companyId)
        => await _db.Warehouses.Where(w => w.CompanyId == companyId && w.IsActive).OrderBy(w => w.WarehouseCode)
            .Select(w => new SelectOption(w.RecId, w.WarehouseCode + " - " + w.Name)).ToListAsync();

    private static void PopulateOptionsAsync(IReadOnlyList<SelectOption> _, IReadOnlyList<SelectOption> __) { }
}


