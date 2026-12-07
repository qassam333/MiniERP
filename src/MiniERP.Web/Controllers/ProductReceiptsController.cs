using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Procurement;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class ProductReceiptsController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    private readonly INumberSequenceService _numberSequences;
    private readonly IInventoryService _inventory;

    public ProductReceiptsController(MiniErpDbContext db, ICompanyContextService companyContext, INumberSequenceService numberSequences, IInventoryService inventory)
    {
        _db = db;
        _companyContext = companyContext;
        _numberSequences = numberSequences;
        _inventory = inventory;
    }

    [Authorize(Policy = "Permission:" + Permissions.ProductReceiptsRead)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await _db.ProductReceipts
            .Where(x => x.CompanyId == companyId.Value)
            .OrderByDescending(x => x.RecId)
            .Select(x => new ProductReceiptRowViewModel
            {
                RecId = x.RecId,
                ReceiptNumber = x.ReceiptNumber,
                PurchaseOrderNumber = _db.PurchaseOrders.Where(p => p.RecId == x.PurchaseOrderId).Select(p => p.OrderNumber).FirstOrDefault() ?? "",
                VendorName = _db.Vendors.Where(v => v.RecId == x.VendorId).Select(v => v.Name).FirstOrDefault() ?? "",
                ReceiptDate = x.ReceiptDate,
                WarehouseName = _db.Warehouses.Where(w => w.RecId == x.WarehouseId).Select(w => w.Name).FirstOrDefault() ?? ""
            }).ToListAsync();

        return View(new ProductReceiptListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.ProductReceiptsRead)]
    public async Task<IActionResult> Details(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var receipt = await _db.ProductReceipts.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (receipt is null) return NotFound();

        ViewBag.PurchaseOrderNumber = await _db.PurchaseOrders.Where(p => p.RecId == receipt.PurchaseOrderId).Select(p => p.OrderNumber).FirstOrDefaultAsync() ?? "";
        ViewBag.VendorName = await _db.Vendors.Where(v => v.RecId == receipt.VendorId).Select(v => v.Name).FirstOrDefaultAsync() ?? "";
        ViewBag.WarehouseName = await _db.Warehouses.Where(w => w.RecId == receipt.WarehouseId).Select(w => w.Name).FirstOrDefaultAsync() ?? "";
        ViewBag.Products = await _db.Products.Where(p => p.CompanyId == companyId.Value).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);
        return View(receipt);
    }

    [Authorize(Policy = "Permission:" + Permissions.ProductReceiptsManage)]
    public async Task<IActionResult> Create(long purchaseOrderId)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var po = await _db.PurchaseOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == purchaseOrderId && x.CompanyId == ctx.Value.CompanyId);
        if (po is null) return NotFound();
        if (po.Status is not (Domain.Enums.PurchaseOrderStatus.Confirmed or Domain.Enums.PurchaseOrderStatus.PartiallyReceived))
        {
            TempData["Error"] = "Only confirmed purchase orders can be received.";
            return RedirectToAction("Details", "PurchaseOrders", new { id = purchaseOrderId });
        }

        var model = await BuildCreateModelAsync(ctx.Value.CompanyId, po);
        if (model.Lines.All(l => l.RemainingQuantity <= 0))
        {
            TempData["Error"] = "This purchase order is already fully received.";
            return RedirectToAction("Details", "PurchaseOrders", new { id = purchaseOrderId });
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.ProductReceiptsManage)]
    public async Task<IActionResult> Create(ProductReceiptCreateViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var po = await _db.PurchaseOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == model.PurchaseOrderId && x.CompanyId == ctx.Value.CompanyId);
        if (po is null) return NotFound();
        if (po.Status is not (Domain.Enums.PurchaseOrderStatus.Confirmed or Domain.Enums.PurchaseOrderStatus.PartiallyReceived))
            ModelState.AddModelError(string.Empty, "Only confirmed purchase orders can be received.");
        if (!await _db.Warehouses.AnyAsync(w => w.RecId == model.WarehouseId && w.CompanyId == ctx.Value.CompanyId && w.IsActive))
            ModelState.AddModelError(nameof(model.WarehouseId), "Select a valid active warehouse.");

        var toReceive = model.Lines.Where(l => l.ReceiveNow > 0).ToList();
        if (toReceive.Count == 0)
            ModelState.AddModelError(string.Empty, "Enter a quantity to receive for at least one line.");

        foreach (var input in toReceive)
        {
            var line = po.Lines.FirstOrDefault(l => l.RecId == input.PurchaseOrderLineId);
            if (line is null)
            {
                ModelState.AddModelError(string.Empty, "A receipt line does not belong to this purchase order.");
                break;
            }
            if (input.ReceiveNow > line.RemainingQuantity)
            {
                ModelState.AddModelError(string.Empty, $"Cannot receive more than remaining quantity for line {line.LineNumber}.");
                break;
            }
        }

        if (!ModelState.IsValid)
        {
            var refill = await BuildCreateModelAsync(ctx.Value.CompanyId, po);
            refill.ReceiptDate = model.ReceiptDate;
            refill.WarehouseId = model.WarehouseId;
            refill.Notes = model.Notes;
            foreach (var line in refill.Lines)
                line.ReceiveNow = model.Lines.FirstOrDefault(x => x.PurchaseOrderLineId == line.PurchaseOrderLineId)?.ReceiveNow ?? 0;
            return View(refill);
        }

        var number = await _numberSequences.NextAsync("GRN");
        var receipt = new ProductReceipt(ctx.Value.CompanyId, ctx.Value.DataAreaId, number, po.RecId, po.VendorId, model.ReceiptDate, model.WarehouseId, model.Notes);
        foreach (var input in toReceive)
        {
            var line = po.Lines.Single(l => l.RecId == input.PurchaseOrderLineId);
            po.ApplyReceipt(line.RecId, input.ReceiveNow);
            receipt.AddLine(line.RecId, line.ProductId, input.ReceiveNow);
            await _inventory.ReceiveAsync(ctx.Value.CompanyId, ctx.Value.DataAreaId, line.ProductId, model.WarehouseId, input.ReceiveNow,
                "ProductReceipt", null, number, $"PO {po.OrderNumber} line {line.LineNumber}");
        }

        _db.ProductReceipts.Add(receipt);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = receipt.RecId });
    }

    private async Task<ProductReceiptCreateViewModel> BuildCreateModelAsync(long companyId, PurchaseOrder po)
    {
        var vendorName = await _db.Vendors.Where(v => v.RecId == po.VendorId).Select(v => v.Name).FirstOrDefaultAsync() ?? "";
        var productNames = await _db.Products.Where(p => p.CompanyId == companyId).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);
        var warehouses = await _db.Warehouses.Where(w => w.CompanyId == companyId && w.IsActive).OrderBy(w => w.WarehouseCode)
            .Select(w => new SelectOption(w.RecId, w.WarehouseCode + " - " + w.Name)).ToListAsync();

        return new ProductReceiptCreateViewModel
        {
            PurchaseOrderId = po.RecId,
            PurchaseOrderNumber = po.OrderNumber,
            VendorName = vendorName,
            WarehouseOptions = warehouses,
            Lines = po.Lines.OrderBy(l => l.LineNumber).Select(l => new ProductReceiptLineInputModel
            {
                PurchaseOrderLineId = l.RecId,
                ProductId = l.ProductId,
                ProductLabel = productNames.TryGetValue(l.ProductId, out var name) ? name : l.ProductId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                OrderedQuantity = l.Quantity,
                ReceivedQuantity = l.ReceivedQuantity,
                RemainingQuantity = l.RemainingQuantity,
                ReceiveNow = 0
            }).ToList()
        };
    }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var company = await _db.Companies.Where(c => c.RecId == companyId.Value).Select(c => new { c.RecId, c.DataAreaId }).FirstOrDefaultAsync();
        return company is null ? null : (company.RecId, company.DataAreaId);
    }
}
