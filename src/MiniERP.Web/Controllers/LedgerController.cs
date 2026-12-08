using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public sealed class LedgerController : Controller
{
    private readonly MiniErpDbContext _db;
    private readonly ICompanyContextService _companyContext;

    public LedgerController(MiniErpDbContext db, ICompanyContextService companyContext)
    { _db = db; _companyContext = companyContext; }

    [Authorize(Policy = "Permission:" + Permissions.LedgerView)]
    public async Task<IActionResult> Index()
    {
        var companyId = _companyContext.CompanyId;
        if (!companyId.HasValue) { TempData["Error"] = "Select a company first."; return RedirectToAction("Select", "Company"); }

        var entries = await (from e in _db.LedgerEntries
                             join a in _db.MainAccounts on e.MainAccountId equals a.RecId
                             where e.CompanyId == companyId.Value
                             orderby e.PostingDate descending, e.RecId descending
                             select new LedgerEntryRowViewModel
                             {
                                 PostingDate = e.PostingDate,
                                 AccountNumber = a.AccountNumber,
                                 AccountName = a.Name,
                                 DebitAmount = e.DebitAmount,
                                 CreditAmount = e.CreditAmount,
                                 Description = e.Description,
                                 SourceType = e.SourceType.ToString(),
                                 SourceNumber = e.SourceNumber,
                                 Reference = e.Reference
                             }).Take(500).ToListAsync();

        var trial = await (from a in _db.MainAccounts
                           where a.CompanyId == companyId.Value
                           join e in _db.LedgerEntries.Where(x => x.CompanyId == companyId.Value) on a.RecId equals e.MainAccountId into gj
                           from e in gj.DefaultIfEmpty()
                           group new { a, e } by new { a.RecId, a.AccountNumber, a.Name, AccountType = a.AccountType.ToString() } into g
                           select new TrialBalanceRowViewModel
                           {
                               AccountNumber = g.Key.AccountNumber,
                               AccountName = g.Key.Name,
                               AccountType = g.Key.AccountType,
                               Debit = g.Sum(x => x.e != null ? x.e.DebitAmount : 0m),
                               Credit = g.Sum(x => x.e != null ? x.e.CreditAmount : 0m),
                               Balance = g.Sum(x => x.e != null ? x.e.DebitAmount - x.e.CreditAmount : 0m)
                           })
            .OrderBy(x => x.AccountNumber)
            .ToListAsync();

        var ap = await (from i in _db.VendorInvoices
                        join v in _db.Vendors on i.VendorId equals v.RecId
                        where i.CompanyId == companyId.Value && i.Status != Domain.Enums.VendorInvoiceStatus.Cancelled
                        orderby i.DueDate
                        select new AgingRowViewModel
                        {
                            Counterparty = v.Name,
                            DocumentNumber = i.InvoiceNumber,
                            DocumentDate = i.InvoiceDate,
                            DueDate = i.DueDate ?? i.InvoiceDate,
                            TotalAmount = i.TotalAmount,
                            PaidAmount = 0m,
                            OpenAmount = i.TotalAmount,
                            Status = i.Status.ToString()
                        }).Take(200).ToListAsync();

        var ar = await (from i in _db.CustomerInvoices
                        join c in _db.Customers on i.CustomerId equals c.RecId
                        where i.CompanyId == companyId.Value && i.Status != Domain.Enums.CustomerInvoiceStatus.Cancelled
                        orderby i.DueDate
                        select new AgingRowViewModel
                        {
                            Counterparty = c.Name,
                            DocumentNumber = i.InvoiceNumber,
                            DocumentDate = i.InvoiceDate,
                            DueDate = i.DueDate,
                            TotalAmount = i.TotalAmount,
                            PaidAmount = i.PaidAmount,
                            OpenAmount = i.TotalAmount - i.PaidAmount,
                            Status = i.Status.ToString()
                        }).Take(200).ToListAsync();

        return View(new FinanceLedgerViewModel { Entries = entries, TrialBalance = trial, AccountsPayable = ap, AccountsReceivable = ar });
    }
}
