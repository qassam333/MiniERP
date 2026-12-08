using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class CustomerInvoicesController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;

    public CustomerInvoicesController(MiniErpDbContext db, ICompanyContextService companyContext)
    {
        _db = db;
        _companyContext = companyContext;
    }

    [Authorize(Policy = "Permission:" + Permissions.CustomerInvoicesRead)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var items = await (from i in _db.CustomerInvoices
                           join c in _db.Customers on i.CustomerId equals c.RecId
                           join so in _db.SalesOrders on i.SalesOrderId equals so.RecId
                           where i.CompanyId == companyId.Value
                           orderby i.RecId descending
                           select new CustomerInvoiceListItemViewModel
                           {
                               RecId = i.RecId,
                               InvoiceNumber = i.InvoiceNumber,
                               CustomerName = c.Name,
                               SalesOrderNumber = so.OrderNumber,
                               InvoiceDate = i.InvoiceDate,
                               DueDate = i.DueDate,
                               TotalAmount = i.TotalAmount,
                               PaidAmount = i.PaidAmount,
                               Status = i.Status
                           }).Take(200).ToListAsync();
        return View(new CustomerInvoiceListViewModel { Items = items });
    }

    [Authorize(Policy = "Permission:" + Permissions.CustomerInvoicesRead)]
    public async Task<IActionResult> Details(long id)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var inv = await _db.CustomerInvoices.Include(x => x.Lines).FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (inv is null) return NotFound();

        var customer = await _db.Customers.Where(x => x.RecId == inv.CustomerId).Select(x => x.Name).FirstOrDefaultAsync() ?? "(unknown)";
        var so = await _db.SalesOrders.Where(x => x.RecId == inv.SalesOrderId).Select(x => new { x.OrderNumber, x.RecId }).FirstOrDefaultAsync();
        var products = await _db.Products.Where(p => p.CompanyId == companyId.Value).ToDictionaryAsync(p => p.RecId, p => p.ProductNumber + " - " + p.Name);

        return View(new CustomerInvoiceDetailsViewModel
        {
            RecId = inv.RecId,
            InvoiceNumber = inv.InvoiceNumber,
            CustomerName = customer,
            SalesOrderNumber = so?.OrderNumber ?? inv.SalesOrderId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            SalesOrderId = inv.SalesOrderId,
            InvoiceDate = inv.InvoiceDate,
            DueDate = inv.DueDate,
            CurrencyCode = inv.CurrencyCode,
            TotalAmount = inv.TotalAmount,
            PaidAmount = inv.PaidAmount,
            Status = inv.Status,
            Lines = inv.Lines.Select(l => new CustomerInvoiceLineRowViewModel
            {
                Product = products.TryGetValue(l.ProductId, out var name) ? name : l.ProductId.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                DiscountPercent = l.DiscountPercent,
                LineAmount = l.LineAmount
            }).ToList()
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "Permission:" + Permissions.CustomerInvoicesManage)]
    public async Task<IActionResult> RegisterPayment(long id, decimal amount)
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var inv = await _db.CustomerInvoices.FirstOrDefaultAsync(x => x.RecId == id && x.CompanyId == companyId.Value);
        if (inv is null) return NotFound();
        try
        {
            inv.ApplyPayment(amount);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Payment registered for invoice {inv.InvoiceNumber}.";
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
        {
            TempData["Error"] = ex.Message;
        }
        return RedirectToAction(nameof(Details), new { id });
    }
}
