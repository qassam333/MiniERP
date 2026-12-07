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
public sealed class VendorInvoicesController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    private readonly INumberSequenceService _numberSequences;

    public VendorInvoicesController(MiniErpDbContext db, ICompanyContextService companyContext, INumberSequenceService numberSequences)
    {
        _db = db;
        _companyContext = companyContext;
        _numberSequences = numberSequences;
    }

    [Authorize(Policy = "Permission:" + Permissions.VendorInvoicesRead)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await _db.VendorInvoices
            .Where(x => x.CompanyId == companyId.Value)
            .OrderByDescending(x => x.RecId)
            .Select(x => new VendorInvoiceRowViewModel
            {
                RecId = x.RecId,
                InvoiceNumber = x.InvoiceNumber,
                VendorInvoiceNumber = x.VendorInvoiceNumber,
                PurchaseOrderNumber = _db.PurchaseOrders.Where(p => p.RecId == x.PurchaseOrderId).Select(p => p.OrderNumber).FirstOrDefault() ?? "",
                VendorName = _db.Vendors.Where(v => v.RecId == x.VendorId).Select(v => v.Name).FirstOrDefault() ?? "",
                InvoiceDate = x.InvoiceDate,
                Status = x.Status.ToString(),
                TotalAmount = x.TotalAmount,
                CurrencyCode = x.CurrencyCode
            }).ToListAsync();

        return View(new VendorInvoiceListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.VendorInvoicesRead)]
    public async Task<IActionResult> Details(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var invoice = await _db.VendorInvoices.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (invoice is null) return NotFound();

        ViewBag.PurchaseOrderNumber = await _db.PurchaseOrders.Where(p => p.RecId == invoice.PurchaseOrderId).Select(p => p.OrderNumber).FirstOrDefaultAsync() ?? "";
        ViewBag.VendorName = await _db.Vendors.Where(v => v.RecId == invoice.VendorId).Select(v => v.Name).FirstOrDefaultAsync() ?? "";
        ViewBag.Products = await _db.Products.Where(p => p.CompanyId == companyId.Value).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);
        return View(invoice);
    }

    [Authorize(Policy = "Permission:" + Permissions.VendorInvoicesManage)]
    public async Task<IActionResult> Create(long purchaseOrderId)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var po = await _db.PurchaseOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == purchaseOrderId && x.CompanyId == ctx.Value.CompanyId);
        if (po is null) return NotFound();
        if (po.Status is not (Domain.Enums.PurchaseOrderStatus.PartiallyReceived or Domain.Enums.PurchaseOrderStatus.Received or Domain.Enums.PurchaseOrderStatus.Invoiced))
        {
            TempData["Error"] = "Only received purchase orders can be invoiced.";
            return RedirectToAction("Details", "PurchaseOrders", new { id = purchaseOrderId });
        }

        var model = await BuildCreateModelAsync(ctx.Value.CompanyId, po);
        if (model.Lines.All(l => l.RemainingToInvoiceQuantity <= 0))
        {
            TempData["Error"] = "This purchase order is already fully invoiced.";
            return RedirectToAction("Details", "PurchaseOrders", new { id = purchaseOrderId });
        }
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.VendorInvoicesManage)]
    public async Task<IActionResult> Create(VendorInvoiceCreateViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var po = await _db.PurchaseOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == model.PurchaseOrderId && x.CompanyId == ctx.Value.CompanyId);
        if (po is null) return NotFound();
        if (po.Status is not (Domain.Enums.PurchaseOrderStatus.PartiallyReceived or Domain.Enums.PurchaseOrderStatus.Received or Domain.Enums.PurchaseOrderStatus.Invoiced))
            ModelState.AddModelError(string.Empty, "Only received purchase orders can be invoiced.");
        if (string.IsNullOrWhiteSpace(model.VendorInvoiceNumber))
            ModelState.AddModelError(nameof(model.VendorInvoiceNumber), "Vendor invoice number is required.");

        var toInvoice = model.Lines.Where(l => l.InvoiceNow > 0).ToList();
        if (toInvoice.Count == 0)
            ModelState.AddModelError(string.Empty, "Enter a quantity to invoice for at least one line.");

        foreach (var input in toInvoice)
        {
            var line = po.Lines.FirstOrDefault(l => l.RecId == input.PurchaseOrderLineId);
            if (line is null) { ModelState.AddModelError(string.Empty, "An invoice line does not belong to this purchase order."); break; }
            if (input.InvoiceNow > line.RemainingToInvoiceQuantity)
            { ModelState.AddModelError(string.Empty, $"Cannot invoice more than the received uninvoiced quantity for line {line.LineNumber}."); break; }
        }

        if (!ModelState.IsValid)
        {
            var refill = await BuildCreateModelAsync(ctx.Value.CompanyId, po);
            refill.VendorInvoiceNumber = model.VendorInvoiceNumber;
            refill.InvoiceDate = model.InvoiceDate;
            refill.DueDate = model.DueDate;
            refill.Notes = model.Notes;
            foreach (var line in refill.Lines)
                line.InvoiceNow = model.Lines.FirstOrDefault(x => x.PurchaseOrderLineId == line.PurchaseOrderLineId)?.InvoiceNow ?? 0;
            return View(refill);
        }

        var number = await _numberSequences.NextAsync("VI");
        var invoice = new VendorInvoice(ctx.Value.CompanyId, ctx.Value.DataAreaId, number, model.VendorInvoiceNumber, po.RecId, po.VendorId, model.InvoiceDate, model.DueDate, po.CurrencyCode, model.Notes);
        foreach (var input in toInvoice)
        {
            var line = po.Lines.Single(l => l.RecId == input.PurchaseOrderLineId);
            po.ApplyInvoice(line.RecId, input.InvoiceNow);
            invoice.AddLine(line.RecId, line.ProductId, input.InvoiceNow, line.UnitPrice);
        }
        invoice.Post();

        _db.VendorInvoices.Add(invoice);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = invoice.RecId });
    }

    private async Task<VendorInvoiceCreateViewModel> BuildCreateModelAsync(long companyId, PurchaseOrder po)
    {
        var vendorName = await _db.Vendors.Where(v => v.RecId == po.VendorId).Select(v => v.Name).FirstOrDefaultAsync() ?? "";
        var productNames = await _db.Products.Where(p => p.CompanyId == companyId).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);

        return new VendorInvoiceCreateViewModel
        {
            PurchaseOrderId = po.RecId,
            PurchaseOrderNumber = po.OrderNumber,
            VendorName = vendorName,
            CurrencyCode = po.CurrencyCode,
            Lines = po.Lines.OrderBy(l => l.LineNumber).Select(l => new VendorInvoiceLineInputModel
            {
                PurchaseOrderLineId = l.RecId,
                ProductId = l.ProductId,
                ProductLabel = productNames.TryGetValue(l.ProductId, out var name) ? name : l.ProductId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                OrderedQuantity = l.Quantity,
                ReceivedQuantity = l.ReceivedQuantity,
                InvoicedQuantity = l.InvoicedQuantity,
                RemainingToInvoiceQuantity = l.RemainingToInvoiceQuantity,
                UnitPrice = l.UnitPrice,
                InvoiceNow = 0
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
