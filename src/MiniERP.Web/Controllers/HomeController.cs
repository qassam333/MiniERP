using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MiniERP.Infrastructure.Services;
using MiniERP.Web.ViewModels;

namespace MiniERP.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly IWebHostEnvironment _environment;
    private readonly ICompanyContextService _companyContext;

    public HomeController(IWebHostEnvironment environment, ICompanyContextService companyContext)
    {
        _environment = environment;
        _companyContext = companyContext;
    }

    public async Task<IActionResult> Index()
    {
        var active = await _companyContext.GetActiveCompanyAsync();
        var model = new DashboardViewModel
        {
            EnvironmentName = _environment.EnvironmentName,
            CompanyName = active?.Name ?? "No company selected",
            DataAreaId = active?.DataAreaId,
            Modules =
            [
                new() { Name = "System Administration", Description = "Companies, users, roles, number sequences, audit.", Status = "Foundation", Icon = "bi-gear" },
                new() { Name = "Master Data", Description = "Products, customers, vendors, warehouses, currencies.", Status = "Done", Icon = "bi-database" },
                new() { Name = "Procurement", Description = "Purchase orders, receipts, vendor invoices.", Status = "Done", Icon = "bi-cart3" },
                new() { Name = "Inventory", Description = "On-hand, transactions, transfers, adjustments.", Status = "Done", Icon = "bi-box-seam" },
                new() { Name = "Sales", Description = "Quotations, orders, shipments, customer invoices.", Status = "Done", Icon = "bi-receipt" },
                new() { Name = "Finance", Description = "General ledger, journals, AP/AR, reporting.", Status = "Done", Icon = "bi-bank" },
                new() { Name = "Workflow", Description = "Approvals, assignments, history, escalation.", Status = "Done", Icon = "bi-diagram-3" },
                new() { Name = "Human Resources", Description = "Employees, departments, positions.", Status = "Done", Icon = "bi-people" },
                new() { Name = "Reports", Description = "Operational and financial analytics.", Status = "Done", Icon = "bi-bar-chart" }
            ]
        };

        return View(model);
    }

    [AllowAnonymous]
    public IActionResult Privacy() => View();

    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() => View(new Models.ErrorViewModel { RequestId = System.Diagnostics.Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
