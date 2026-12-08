using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;
using System.Globalization;
using System.Text;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class ReportsController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;

    public ReportsController(MiniErpDbContext db, ICompanyContextService companyContext)
    {
        _db = db;
        _companyContext = companyContext;
    }

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> Index() => await Dashboard();

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> Dashboard()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var model = new ReportsDashboardViewModel
        {
            InventoryValue = await InventoryValuationQuery(companyId.Value).SumAsync(x => x.Value),
            OpenPayables = await _db.VendorInvoices.Where(x => x.CompanyId == companyId.Value && x.Status != VendorInvoiceStatus.Cancelled).SumAsync(x => x.TotalAmount),
            OpenReceivables = await _db.CustomerInvoices.Where(x => x.CompanyId == companyId.Value && x.Status != CustomerInvoiceStatus.Cancelled).SumAsync(x => x.TotalAmount - x.PaidAmount),
            LedgerDebit = await _db.LedgerEntries.Where(x => x.CompanyId == companyId.Value).SumAsync(x => x.DebitAmount),
            LedgerCredit = await _db.LedgerEntries.Where(x => x.CompanyId == companyId.Value).SumAsync(x => x.CreditAmount),
            OpenPurchaseOrders = await _db.PurchaseOrders.CountAsync(x => x.CompanyId == companyId.Value && x.Status != PurchaseOrderStatus.Cancelled && x.Status != PurchaseOrderStatus.Invoiced && x.Status != PurchaseOrderStatus.Received),
            OpenSalesOrders = await _db.SalesOrders.CountAsync(x => x.CompanyId == companyId.Value && x.Status != SalesOrderStatus.Cancelled && x.Status != SalesOrderStatus.Closed && x.Status != SalesOrderStatus.Invoiced),
            PendingWorkflows = await _db.WorkflowAssignments.CountAsync(x => x.CompanyId == companyId.Value && x.Status == WorkflowStatus.Pending),
            ActiveEmployees = await _db.Employees.CountAsync(x => x.CompanyId == companyId.Value && x.IsActive),
            ActiveProducts = await _db.Products.CountAsync(x => x.CompanyId == companyId.Value && x.IsActive),
            OpenVendorInvoices = await _db.VendorInvoices.CountAsync(x => x.CompanyId == companyId.Value && x.Status == VendorInvoiceStatus.Posted),
            OpenCustomerInvoices = await _db.CustomerInvoices.CountAsync(x => x.CompanyId == companyId.Value && (x.Status == CustomerInvoiceStatus.Posted || x.Status == CustomerInvoiceStatus.PartiallyPaid)),
            PurchaseOrderStatuses = await _db.PurchaseOrders.Where(x => x.CompanyId == companyId.Value).GroupBy(x => x.Status)
                .Select(g => new StatusCountRowViewModel { Status = g.Key.ToString(), Count = g.Count(), Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(),
            SalesOrderStatuses = await _db.SalesOrders.Where(x => x.CompanyId == companyId.Value).GroupBy(x => x.Status)
                .Select(g => new StatusCountRowViewModel { Status = g.Key.ToString(), Count = g.Count(), Amount = g.Sum(x => x.TotalAmount) }).ToListAsync(),
            RecentDocuments = await BuildRecentDocumentsAsync(companyId.Value)
        };
        return View(model);
    }

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> InventoryValuation()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return RedirectToAction("Select", "Company");
        var rows = await InventoryValuationQuery(companyId.Value).OrderByDescending(x => x.Value).ToListAsync();
        ViewBag.TotalValue = rows.Sum(x => x.Value);
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> ExportInventoryValuation()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return RedirectToAction("Select", "Company");
        var rows = await InventoryValuationQuery(companyId.Value).OrderBy(x => x.ProductNumber).ToListAsync();
        var sb = new StringBuilder();
        sb.AppendLine("Product,Name,Warehouse,Location,OnHand,Reserved,Available,UnitCost,Value");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(',', new[]
            {
                Csv(r.ProductNumber), Csv(r.ProductName), Csv(r.Warehouse), Csv(r.Location),
                r.OnHand.ToString("0.####", CultureInfo.InvariantCulture),
                r.Reserved.ToString("0.####", CultureInfo.InvariantCulture),
                r.Available.ToString("0.####", CultureInfo.InvariantCulture),
                r.UnitCost.ToString("0.####", CultureInfo.InvariantCulture),
                r.Value.ToString("0.####", CultureInfo.InvariantCulture)
            }));
        }
        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "inventory-valuation.csv");
    }

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> SalesSummary()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return RedirectToAction("Select", "Company");
        var rows = await (from i in _db.CustomerInvoices
                          join c in _db.Customers on i.CustomerId equals c.RecId
                          where i.CompanyId == companyId.Value
                          orderby i.InvoiceDate descending
                          select new SalesSummaryRowViewModel
                          {
                              InvoiceNumber = i.InvoiceNumber,
                              Customer = c.Name,
                              InvoiceDate = i.InvoiceDate,
                              DueDate = i.DueDate,
                              Total = i.TotalAmount,
                              Paid = i.PaidAmount,
                              Open = i.TotalAmount - i.PaidAmount,
                              Status = i.Status.ToString()
                          }).Take(500).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> PurchasingSummary()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return RedirectToAction("Select", "Company");
        var rows = await (from i in _db.VendorInvoices
                          join v in _db.Vendors on i.VendorId equals v.RecId
                          join po in _db.PurchaseOrders on i.PurchaseOrderId equals po.RecId
                          where i.CompanyId == companyId.Value
                          orderby i.InvoiceDate descending
                          select new PurchasingSummaryRowViewModel
                          {
                              InvoiceNumber = i.InvoiceNumber,
                              Vendor = v.Name,
                              PurchaseOrder = po.OrderNumber,
                              InvoiceDate = i.InvoiceDate,
                              Total = i.TotalAmount,
                              Status = i.Status.ToString()
                          }).Take(500).ToListAsync();
        return View(rows);
    }

    [Authorize(Policy = "Permission:" + Permissions.ReportsView)]
    public async Task<IActionResult> FinanceSummary()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) return RedirectToAction("Select", "Company");
        var trial = await (from a in _db.MainAccounts
                           where a.CompanyId == companyId.Value
                           join e in _db.LedgerEntries.Where(x => x.CompanyId == companyId.Value) on a.RecId equals e.MainAccountId into gj
                           from e in gj.DefaultIfEmpty()
                           group new { a, e } by new { a.AccountNumber, a.Name, AccountType = a.AccountType.ToString() } into g
                           select new TrialBalanceRowViewModel
                           {
                               AccountNumber = g.Key.AccountNumber,
                               AccountName = g.Key.Name,
                               AccountType = g.Key.AccountType,
                               Debit = g.Sum(x => x.e != null ? x.e.DebitAmount : 0m),
                               Credit = g.Sum(x => x.e != null ? x.e.CreditAmount : 0m),
                               Balance = g.Sum(x => x.e != null ? x.e.DebitAmount - x.e.CreditAmount : 0m)
                           }).OrderBy(x => x.AccountNumber).ToListAsync();
        var entries = await (from e in _db.LedgerEntries
                             join a in _db.MainAccounts on e.MainAccountId equals a.RecId
                             where e.CompanyId == companyId.Value
                             orderby e.PostingDate descending, e.RecId descending
                             select new LedgerEntryRowViewModel
                             {
                                 PostingDate = e.PostingDate, AccountNumber = a.AccountNumber, AccountName = a.Name,
                                 DebitAmount = e.DebitAmount, CreditAmount = e.CreditAmount, Description = e.Description,
                                 SourceType = e.SourceType.ToString(), SourceNumber = e.SourceNumber, Reference = e.Reference
                             }).Take(50).ToListAsync();
        return View(new FinanceSummaryViewModel { TrialBalance = trial, RecentEntries = entries });
    }

    private IQueryable<InventoryValuationRowViewModel> InventoryValuationQuery(long companyId)
    {
        return from h in _db.InventoryOnHands
               join p in _db.Products on h.ProductId equals p.RecId
               join w in _db.Warehouses on h.WarehouseId equals w.RecId
               join l in _db.Locations on h.LocationId equals l.RecId into lj
               from l in lj.DefaultIfEmpty()
               where h.CompanyId == companyId
               select new InventoryValuationRowViewModel
               {
                   ProductNumber = p.ProductNumber,
                   ProductName = p.Name,
                   Warehouse = w.WarehouseCode,
                   Location = l != null ? l.LocationCode : "-",
                   OnHand = h.OnHandQuantity,
                   Reserved = h.ReservedQuantity,
                   Available = h.OnHandQuantity - h.ReservedQuantity,
                   UnitCost = p.BasePurchasePrice ?? 0m,
                   Value = h.OnHandQuantity * (p.BasePurchasePrice ?? 0m)
               };
    }

    private async Task<IReadOnlyList<RecentDocumentRowViewModel>> BuildRecentDocumentsAsync(long companyId)
    {
        var pos = await (from po in _db.PurchaseOrders
                         join v in _db.Vendors on po.VendorId equals v.RecId
                         where po.CompanyId == companyId
                         orderby po.OrderDate descending, po.RecId descending
                         select new RecentDocumentRowViewModel { Type = "Purchase order", Number = po.OrderNumber, Counterparty = v.Name, Date = po.OrderDate, Amount = po.TotalAmount, Status = po.Status.ToString() })
            .Take(8).ToListAsync();
        var sos = await (from so in _db.SalesOrders
                         join c in _db.Customers on so.CustomerId equals c.RecId
                         where so.CompanyId == companyId
                         orderby so.OrderDate descending, so.RecId descending
                         select new RecentDocumentRowViewModel { Type = "Sales order", Number = so.OrderNumber, Counterparty = c.Name, Date = so.OrderDate, Amount = so.TotalAmount, Status = so.Status.ToString() })
            .Take(8).ToListAsync();
        var vis = await (from vi in _db.VendorInvoices
                         join v in _db.Vendors on vi.VendorId equals v.RecId
                         where vi.CompanyId == companyId
                         orderby vi.InvoiceDate descending, vi.RecId descending
                         select new RecentDocumentRowViewModel { Type = "Vendor invoice", Number = vi.InvoiceNumber, Counterparty = v.Name, Date = vi.InvoiceDate, Amount = vi.TotalAmount, Status = vi.Status.ToString() })
            .Take(8).ToListAsync();
        return pos.Concat(sos).Concat(vis).OrderByDescending(x => x.Date).Take(15).ToList();
    }

    private static string Csv(string value) => value.Contains(',') || value.Contains('"') ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
}
