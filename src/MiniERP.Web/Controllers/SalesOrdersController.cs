using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Sales;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class SalesOrdersController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;
    private readonly INumberSequenceService _numberSequences;
    private readonly IInventoryService _inventory;

    public SalesOrdersController(MiniErpDbContext db, ICompanyContextService companyContext, INumberSequenceService numberSequences, IInventoryService inventory)
    {
        _db = db;
        _companyContext = companyContext;
        _numberSequences = numberSequences;
        _inventory = inventory;
    }

    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersRead)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await (from o in _db.SalesOrders
                           join c in _db.Customers on o.CustomerId equals c.RecId
                           where o.CompanyId == companyId.Value
                           orderby o.RecId descending
                           select new SalesOrderListItemViewModel
                           {
                               RecId = o.RecId,
                               OrderNumber = o.OrderNumber,
                               CustomerName = c.Name,
                               OrderDate = o.OrderDate,
                               CurrencyCode = o.CurrencyCode,
                               TotalAmount = o.TotalAmount,
                               Status = o.Status
                           }).Take(200).ToListAsync();
        return View(new SalesOrderListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersRead)]
    public async Task<IActionResult> Details(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (order is null) return NotFound();

        var customer = await _db.Customers.Where(x => x.RecId == order.CustomerId).Select(x => x.Name).FirstOrDefaultAsync() ?? "(unknown)";
        var warehouse = order.DefaultWarehouseId.HasValue
            ? await _db.Warehouses.Where(x => x.RecId == order.DefaultWarehouseId.Value).Select(x => x.WarehouseCode + " - " + x.Name).FirstOrDefaultAsync()
            : null;
        var products = await _db.Products.Where(p => p.CompanyId == companyId.Value).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);

        var model = new SalesOrderDetailsViewModel
        {
            RecId = order.RecId,
            OrderNumber = order.OrderNumber,
            CustomerName = customer,
            OrderDate = order.OrderDate,
            RequestedDeliveryDate = order.RequestedDeliveryDate,
            CurrencyCode = order.CurrencyCode,
            WarehouseName = warehouse,
            Status = order.Status,
            Notes = order.Notes,
            TotalAmount = order.TotalAmount,
            Lines = order.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesOrderLineRowViewModel
            {
                RecId = l.RecId,
                LineNumber = l.LineNumber,
                Product = products.TryGetValue(l.ProductId, out var name) ? name : l.ProductId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                DiscountPercent = l.DiscountPercent,
                LineAmount = l.LineAmount,
                ReservedQuantity = l.ReservedQuantity,
                ShippedQuantity = l.ShippedQuantity,
                InvoicedQuantity = l.InvoicedQuantity,
                RemainingQuantity = l.RemainingQuantity
            }).ToList(),
            CanEdit = order.Status == SalesOrderStatus.Draft,
            CanSubmit = order.Status == SalesOrderStatus.Draft,
            CanApprove = order.Status == SalesOrderStatus.Submitted,
            CanReserve = order.Status == SalesOrderStatus.Approved,
            CanShip = order.Status == SalesOrderStatus.Reserved || order.Status == SalesOrderStatus.PartiallyShipped,
            CanInvoice = order.Status == SalesOrderStatus.Shipped || order.Status == SalesOrderStatus.PartiallyShipped || order.Status == SalesOrderStatus.Invoiced,
            CanCancel = order.Status is SalesOrderStatus.Draft or SalesOrderStatus.Submitted or SalesOrderStatus.Approved or SalesOrderStatus.Reserved
        };
        return View(model);
    }

    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Create()
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var model = new SalesOrderEditViewModel { CurrencyCode = await DefaultCurrencyAsync(ctx.Value.CompanyId) ?? "KWD" };
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View("Edit", model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Create(SalesOrderEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId)) { await PopulateOptionsAsync(model, ctx.Value.CompanyId); return View("Edit", model); }

        var number = await _numberSequences.NextAsync("SO");
        var order = new SalesOrder(ctx.Value.CompanyId, ctx.Value.DataAreaId, number, model.CustomerId, model.OrderDate, model.CurrencyCode, model.DefaultWarehouseId);
        order.UpdateHeader(model.CustomerId, model.OrderDate, model.RequestedDeliveryDate, model.CurrencyCode, model.DefaultWarehouseId, model.Notes);
        order.ReplaceLines(model.Lines.Select(l => (l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercent)));
        _db.SalesOrders.Add(order);
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Sales order {order.OrderNumber} created.";
        return RedirectToAction(nameof(Details), new { id = order.RecId });
    }

    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Edit(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Draft) { TempData["Error"] = "Only draft sales orders can be edited."; return RedirectToAction(nameof(Details), new { id }); }

        var model = new SalesOrderEditViewModel
        {
            RecId = order.RecId,
            OrderNumber = order.OrderNumber,
            Status = order.Status,
            CustomerId = order.CustomerId,
            OrderDate = order.OrderDate,
            RequestedDeliveryDate = order.RequestedDeliveryDate,
            CurrencyCode = order.CurrencyCode,
            DefaultWarehouseId = order.DefaultWarehouseId,
            Notes = order.Notes,
            Lines = order.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesOrderLineInputModel { RecId = l.RecId, ProductId = l.ProductId, Quantity = l.Quantity, UnitPrice = l.UnitPrice, DiscountPercent = l.DiscountPercent }).ToList()
        };
        await PopulateOptionsAsync(model, ctx.Value.CompanyId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Edit(long id, SalesOrderEditViewModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Draft) { TempData["Error"] = "Only draft sales orders can be edited."; return RedirectToAction(nameof(Details), new { id }); }
        if (!await ValidateModelAsync(model, ctx.Value.CompanyId)) { await PopulateOptionsAsync(model, ctx.Value.CompanyId); model.RecId = id; model.OrderNumber = order.OrderNumber; return View(model); }

        order.UpdateHeader(model.CustomerId, model.OrderDate, model.RequestedDeliveryDate, model.CurrencyCode, model.DefaultWarehouseId, model.Notes);
        order.ReplaceLines(model.Lines.Select(l => (l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercent)));
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Sales order {order.OrderNumber} updated.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Submit(long id) => await TransitionAsync(id, o => o.Submit(GetCustomerCreditLimit(o.CustomerId)), "submitted", SalesOrderStatus.Draft);

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersApprove)]
    public async Task<IActionResult> Approve(long id) => await TransitionAsync(id, o => o.Approve(), "approved", SalesOrderStatus.Submitted);

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersApprove)]
    public async Task<IActionResult> Reject(long id) => await TransitionAsync(id, o => o.Reject(), "rejected", SalesOrderStatus.Submitted);

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Cancel(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();

        try
        {
            var tx = _db.Database.ProviderName?.EndsWith("InMemory", StringComparison.Ordinal) == true
                ? null
                : await _db.Database.BeginTransactionAsync();
            await using (tx)
            {
                foreach (var line in order.Lines.Where(l => l.InventoryReservationId.HasValue && l.ReservedQuantity > l.ShippedQuantity))
                {
                    await _inventory.ReleaseReservationAsync(ctx.Value.CompanyId, line.InventoryReservationId!.Value);
                }

                order.Cancel();
                await _db.SaveChangesAsync();
                if (tx is not null) await tx.CommitAsync();
            }

            TempData["Success"] = $"Sales order {order.OrderNumber} cancelled.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Reserve(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status != SalesOrderStatus.Approved) { TempData["Error"] = "Only approved sales orders can be reserved."; return RedirectToAction(nameof(Details), new { id }); }
        if (!order.DefaultWarehouseId.HasValue) { TempData["Error"] = "Set a default warehouse before reserving."; return RedirectToAction(nameof(Details), new { id }); }

        try
        {
            var tx = _db.Database.ProviderName?.EndsWith("InMemory", StringComparison.Ordinal) == true
                ? null
                : await _db.Database.BeginTransactionAsync();
            await using (tx)
            {
                foreach (var line in order.Lines.OrderBy(l => l.LineNumber))
                {
                    var remainingToReserve = line.Quantity - line.ReservedQuantity;
                    if (remainingToReserve <= 0) continue;
                    var reservation = await _inventory.ReserveAsync(ctx.Value.CompanyId, ctx.Value.DataAreaId, line.ProductId, order.DefaultWarehouseId.Value, remainingToReserve, "SalesOrder", order.RecId, line.LineNumber);
                    await _db.SaveChangesAsync(); // ensure reservation gets RecId
                    order.ApplyReservation(line.RecId, remainingToReserve, reservation.RecId);
                }
                if (order.Status == SalesOrderStatus.Approved)
                    order.MarkReserved();
                await _db.SaveChangesAsync();
                if (tx is not null) await tx.CommitAsync();
            }
            TempData["Success"] = $"Sales order {order.OrderNumber} reserved.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Ship(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status is not (SalesOrderStatus.Reserved or SalesOrderStatus.PartiallyShipped)) { TempData["Error"] = "Only reserved sales orders can be shipped."; return RedirectToAction(nameof(Details), new { id }); }

        var products = await _db.Products.Where(p => p.CompanyId == ctx.Value.CompanyId).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);
        var model = new SalesShipmentInputModel
        {
            SalesOrderId = order.RecId,
            OrderNumber = order.OrderNumber,
            Lines = order.Lines.OrderBy(l => l.LineNumber).Select(l => new SalesShipmentLineInputModel
            {
                SalesOrderLineId = l.RecId,
                ProductId = l.ProductId,
                Product = products.TryGetValue(l.ProductId, out var name) ? name : l.ProductId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                OrderedQuantity = l.Quantity,
                ReservedQuantity = l.ReservedQuantity,
                ShippedQuantity = l.ShippedQuantity,
                ShipNow = l.ReservedQuantity - l.ShippedQuantity,
                ReservationId = l.InventoryReservationId
            }).ToList()
        };
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.SalesOrdersManage)]
    public async Task<IActionResult> Ship(long id, SalesShipmentInputModel model)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status is not (SalesOrderStatus.Reserved or SalesOrderStatus.PartiallyShipped)) { TempData["Error"] = "Only reserved sales orders can be shipped."; return RedirectToAction(nameof(Details), new { id }); }

        try
        {
            var any = false;
            var tx = _db.Database.ProviderName?.EndsWith("InMemory", StringComparison.Ordinal) == true
                ? null
                : await _db.Database.BeginTransactionAsync();
            await using (tx)
            {
                foreach (var input in model.Lines)
                {
                    if (input.ShipNow <= 0) continue;
                    var line = order.Lines.FirstOrDefault(l => l.RecId == input.SalesOrderLineId) ?? throw new InvalidOperationException("Sales order line was not found.");
                    if (!line.InventoryReservationId.HasValue) throw new InvalidOperationException("Line has no reservation to consume.");
                    await _inventory.ConsumeReservationAsync(ctx.Value.CompanyId, line.InventoryReservationId.Value, input.ShipNow);
                    order.ApplyShipment(line.RecId, input.ShipNow);
                    any = true;
                }
                if (!any) throw new InvalidOperationException("Enter at least one quantity to ship.");
                await _db.SaveChangesAsync();
                if (tx is not null) await tx.CommitAsync();
            }
            TempData["Success"] = $"Shipment posted for sales order {order.OrderNumber}.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Ship), new { id });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.CustomerInvoicesManage)]
    public async Task<IActionResult> CreateInvoice(long id)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (order.Status is not (SalesOrderStatus.Shipped or SalesOrderStatus.PartiallyShipped))
        {
            TempData["Error"] = "Only shipped orders can be invoiced.";
            return RedirectToAction(nameof(Details), new { id });
        }

        try
        {
            var number = await _numberSequences.NextAsync("CI");
            var dueDate = order.OrderDate.AddDays(await GetCustomerPaymentTermsAsync(order.CustomerId));
            var invoice = new CustomerInvoice(ctx.Value.CompanyId, ctx.Value.DataAreaId, number, order.RecId, order.CustomerId, DateTime.UtcNow.Date, dueDate, order.CurrencyCode);
            var any = false;
            foreach (var line in order.Lines.OrderBy(l => l.LineNumber))
            {
                var qty = line.RemainingToInvoiceQuantity;
                if (qty <= 0) continue;
                invoice.AddLine(line.RecId, line.ProductId, qty, line.UnitPrice, line.DiscountPercent);
                order.ApplyInvoice(line.RecId, qty);
                any = true;
            }
            if (!any) throw new InvalidOperationException("There is nothing to invoice.");
            _db.CustomerInvoices.Add(invoice);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Customer invoice {invoice.InvoiceNumber} posted.";
            return RedirectToAction("Details", "CustomerInvoices", new { id = invoice.RecId });
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Details), new { id });
        }
    }

    private async Task<IActionResult> TransitionAsync(long id, Action<SalesOrder> action, string verb, SalesOrderStatus? requiredStatus = null)
    {
        var ctx = await ResolveCompanyAsync();
        if (ctx is null) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }
        var order = await _db.SalesOrders.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == ctx.Value.CompanyId);
        if (order is null) return NotFound();
        if (requiredStatus.HasValue && order.Status != requiredStatus.Value)
        {
            TempData["Error"] = $"Sales order cannot be {verb} from status {order.Status}.";
            return RedirectToAction(nameof(Details), new { id });
        }
        try
        {
            action(order);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Sales order {order.OrderNumber} {verb}.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private decimal GetCustomerCreditLimit(long customerId)
        => _db.Customers.Where(x => x.RecId == customerId).Select(x => x.CreditLimit).FirstOrDefault();

    private async Task<int> GetCustomerPaymentTermsAsync(long customerId)
        => await _db.Customers.Where(x => x.RecId == customerId).Select(x => x.PaymentTermsDays).FirstOrDefaultAsync();

    private async Task<(long CompanyId, string DataAreaId)?> ResolveCompanyAsync()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return null;
        var company = await _db.Companies.Where(c => c.RecId == companyId.Value).Select(c => new { c.RecId, c.DataAreaId }).FirstOrDefaultAsync();
        return company is null ? null : (company.RecId, company.DataAreaId);
    }

    private async Task<bool> ValidateModelAsync(SalesOrderEditViewModel model, long companyId)
    {
        model.Lines = model.Lines.Where(l => l.ProductId > 0 && l.Quantity > 0).ToList();
        if (model.Lines.Count == 0) ModelState.AddModelError(string.Empty, "At least one line is required.");
        if (!await _db.Customers.AnyAsync(x => x.RecId == model.CustomerId && x.CompanyId == companyId && x.IsActive)) ModelState.AddModelError(nameof(model.CustomerId), "Customer is invalid.");
        if (model.DefaultWarehouseId.HasValue && !await _db.Warehouses.AnyAsync(x => x.RecId == model.DefaultWarehouseId.Value && x.CompanyId == companyId && x.IsActive)) ModelState.AddModelError(nameof(model.DefaultWarehouseId), "Warehouse is invalid.");
        var validProducts = await _db.Products.Where(p => p.CompanyId == companyId && p.IsActive).Select(p => p.RecId).ToListAsync();
        foreach (var line in model.Lines) if (!validProducts.Contains(line.ProductId)) ModelState.AddModelError(string.Empty, "One or more products are invalid.");
        return ModelState.IsValid;
    }

    private async Task PopulateOptionsAsync(SalesOrderEditViewModel model, long companyId)
    {
        model.CustomerOptions = await _db.Customers.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.AccountNumber)
            .Select(x => new SelectOption(x.RecId, x.AccountNumber + " - " + x.Name)).ToListAsync();
        model.ProductOptions = await _db.Products.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.ProductNumber)
            .Select(x => new SelectOption(x.RecId, x.ProductNumber + " - " + x.Name)).ToListAsync();
        model.WarehouseOptions = await _db.Warehouses.Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.WarehouseCode)
            .Select(x => new SelectOption(x.RecId, x.WarehouseCode + " - " + x.Name)).ToListAsync();
        model.CurrencyOptions = await _db.Currencies.Where(x => x.IsActive).OrderBy(x => x.Code).Select(x => x.Code).ToListAsync();
        if (model.CurrencyOptions.Count == 0) model.CurrencyOptions = new[] { "KWD", "USD", "EUR" };
    }

    private async Task<string?> DefaultCurrencyAsync(long companyId)
        => await _db.Companies.Where(x => x.RecId == companyId).Select(x => x.DefaultCurrencyCode).FirstOrDefaultAsync();
}
