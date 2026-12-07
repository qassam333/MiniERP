using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class PurchaseOrdersController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    private readonly INumberSequenceService _numberSequences;
    private readonly IAuthorizationService _authorization;

    public PurchaseOrdersController(
        MiniErpDbContext db,
        ICompanyContextService companyContext,
        INumberSequenceService numberSequences,
        IAuthorizationService authorization)
    {
        _db = db;
        _companyContext = companyContext;
        _numberSequences = numberSequences;
        _authorization = authorization;
    }

    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersRead)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await _db.PurchaseOrders
            .Where(x => x.CompanyId == companyId.Value)
            .OrderByDescending(x => x.RecId)
            .Select(x => new PurchaseOrderRowViewModel
            {
                RecId = x.RecId,
                OrderNumber = x.OrderNumber,
                VendorName = _db.Vendors.Where(v => v.RecId == x.VendorId).Select(v => v.Name).FirstOrDefault() ?? "",
                OrderDate = x.OrderDate,
                Status = x.Status,
                CurrencyCode = x.CurrencyCode,
                TotalAmount = x.TotalAmount
            }).ToListAsync();

        return View(new PurchaseOrderListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersRead)]
    public async Task<IActionResult> Details(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var order = await _db.PurchaseOrders
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (order is null) return NotFound();

        ViewBag.VendorName = await _db.Vendors.Where(v => v.RecId == order.VendorId).Select(v => v.Name).FirstOrDefaultAsync() ?? "";
        ViewBag.Products = await _db.Products.Where(p => p.CompanyId == companyId.Value)
            .ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);
        ViewBag.CanManage = (await _authorization.AuthorizeAsync(User, Permissions.GetPolicyName(Permissions.PurchaseOrdersManage))).Succeeded;
        ViewBag.CanApprove = (await _authorization.AuthorizeAsync(User, Permissions.GetPolicyName(Permissions.PurchaseOrdersApprove))).Succeeded;
        ViewBag.CanReceive = (await _authorization.AuthorizeAsync(User, Permissions.GetPolicyName(Permissions.ProductReceiptsManage))).Succeeded;
        ViewBag.CanInvoice = (await _authorization.AuthorizeAsync(User, Permissions.GetPolicyName(Permissions.VendorInvoicesManage))).Succeeded;
        return View(order);
    }

    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    public async Task<IActionResult> Create()
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var model = new PurchaseOrderEditViewModel { OrderDate = DateTime.UtcNow.Date };
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    public async Task<IActionResult> Create(PurchaseOrderEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId))
        { await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View("Edit", model); }

        var number = await _numberSequences.NextAsync("PO");
        var order = new PurchaseOrder(ctx.Value.CompanyId, ctx.Value.DataAreaId, number, model.VendorId, model.OrderDate, model.CurrencyCode);
        order.UpdateHeader(model.VendorId, model.OrderDate, model.RequestedDeliveryDate, model.CurrencyCode, model.Notes);
        order.ReplaceLines(model.Lines.Select(l => (l.ProductId, l.Quantity, l.UnitPrice)));

        _db.PurchaseOrders.Add(order);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = order.RecId });
    }

    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.PurchaseOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status != PurchaseOrderStatus.Draft) { TempData["Error"] = "Only draft purchase orders can be edited."; return RedirectToAction(nameof(Details), new { id }); }

        var model = new PurchaseOrderEditViewModel
        {
            RecId = order.RecId,
            OrderNumber = order.OrderNumber,
            Status = order.Status,
            VendorId = order.VendorId,
            OrderDate = order.OrderDate,
            RequestedDeliveryDate = order.RequestedDeliveryDate,
            CurrencyCode = order.CurrencyCode,
            Notes = order.Notes,
            Lines = order.Lines.OrderBy(l => l.LineNumber).Select(l => new PurchaseOrderLineEditModel
            {
                ProductId = l.ProductId,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice
            }).ToList()
        };
        if (model.Lines.Count == 0) model.Lines.Add(new PurchaseOrderLineEditModel());
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    public async Task<IActionResult> Edit(long id, PurchaseOrderEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.PurchaseOrders.Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status != PurchaseOrderStatus.Draft) { TempData["Error"] = "Only draft purchase orders can be edited."; return RedirectToAction(nameof(Details), new { id }); }
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId))
        { model.RecId = id; model.OrderNumber = order.OrderNumber; model.Status = order.Status; await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View(model); }

        order.UpdateHeader(model.VendorId, model.OrderDate, model.RequestedDeliveryDate, model.CurrencyCode, model.Notes);

        // Replace lines explicitly (remove old tracked rows, then add new ones).
        _db.PurchaseOrderLines.RemoveRange(order.Lines.ToList());
        order.ReplaceLines(model.Lines.Select(l => (l.ProductId, l.Quantity, l.UnitPrice)));

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Details), new { id = order.RecId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    public async Task<IActionResult> Submit(long id) => await TransitionAsync(id, o => o.Submit());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersApprove)]
    public async Task<IActionResult> Approve(long id) => await TransitionAsync(id, o => o.Approve());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersApprove)]
    public async Task<IActionResult> Reject(long id) => await TransitionAsync(id, o => o.Reject());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersApprove)]
    public async Task<IActionResult> Confirm(long id) => await TransitionAsync(id, o => o.Confirm());

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.PurchaseOrdersManage)]
    public async Task<IActionResult> Cancel(long id) => await TransitionAsync(id, o => o.Cancel());

    private async Task<IActionResult> TransitionAsync(long id, Action<PurchaseOrder> action)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.PurchaseOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        try
        {
            action(order);
            await _db.SaveChangesAsync();
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var company = await _db.Companies.Where(c => c.RecId == companyId.Value).Select(c => new { c.RecId, c.DataAreaId }).FirstOrDefaultAsync();
        return company is null ? null : (company.RecId, company.DataAreaId);
    }

    private async Task<bool> ValidateModelAsync(PurchaseOrderEditViewModel model, long companyId)
    {
        model.Lines = model.Lines
            .Where(l => l.ProductId > 0 || l.Quantity != 0 || l.UnitPrice != 0)
            .ToList();

        if (model.Lines.Count == 0)
            ModelState.AddModelError(string.Empty, "At least one line is required.");

        if (!ModelState.IsValid) return false;

        if (!await _db.Vendors.AnyAsync(v => v.RecId == model.VendorId && v.CompanyId == companyId && v.IsActive))
            ModelState.AddModelError(nameof(model.VendorId), "Select a valid active vendor for the active company.");

        var productIds = model.Lines.Select(l => l.ProductId).Distinct().ToList();
        var validProducts = await _db.Products
            .Where(p => p.CompanyId == companyId && p.IsActive && productIds.Contains(p.RecId))
            .Select(p => p.RecId)
            .ToListAsync();

        foreach (var line in model.Lines)
        {
            if (!validProducts.Contains(line.ProductId))
            {
                ModelState.AddModelError(string.Empty, "One or more lines reference an invalid, inactive, or cross-company product.");
                break;
            }
        }

        return ModelState.IsValid;
    }

    private async Task PopulateOptionsAsync(PurchaseOrderEditViewModel model, long companyId)
    {
        model.VendorOptions = await _db.Vendors
            .Where(v => v.CompanyId == companyId && v.IsActive)
            .OrderBy(v => v.AccountNumber)
            .Select(v => new SelectOption(v.RecId, v.AccountNumber + " - " + v.Name))
            .ToListAsync();

        model.ProductOptions = await _db.Products
            .Where(p => p.CompanyId == companyId && p.IsActive)
            .OrderBy(p => p.ProductNumber)
            .Select(p => new ProductOption(p.RecId, p.ProductNumber + " - " + p.Name, p.BasePurchasePrice, p.DefaultCurrencyCode))
            .ToListAsync();
    }
}


