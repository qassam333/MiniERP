using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Entities.Workflow;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.Infrastructure;

namespace MiniERP.IntegrationTests.Web;

public sealed class WorkflowAssignmentTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new("__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly MiniErpWebApplicationFactory _factory;
    public WorkflowAssignmentTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_CanApprovePendingWorkflowAssignment()
    {
        long assignmentId = 0;
        await _factory.SeedAsync(async sp =>
        {
            await FoundationTestData.EnsureSeededAsync(sp);
            await MiniErpWebSeeder.SeedAsync(sp);
            var db = sp.GetRequiredService<MiniErpDbContext>();
            var company = await db.Companies.SingleAsync(x => x.DataAreaId == FoundationTestData.MainCompanyCode);
            var unit = await db.UnitsOfMeasure.FirstOrDefaultAsync(x => x.Code == "PCS");
            if (unit is null) { unit = new UnitOfMeasure("PCS", "Pieces"); db.UnitsOfMeasure.Add(unit); await db.SaveChangesAsync(); }
            var vendor = await db.Vendors.FirstOrDefaultAsync(x => x.CompanyId == company.RecId);
            if (vendor is null) { vendor = new Vendor(company.RecId, company.DataAreaId, "VEND-WF", "Workflow Vendor"); db.Vendors.Add(vendor); await db.SaveChangesAsync(); }
            var product = await db.Products.FirstOrDefaultAsync(x => x.CompanyId == company.RecId);
            if (product is null) { product = new Product(company.RecId, company.DataAreaId, "PROD-WF", "Workflow Product", unit.RecId, ProductType.Item); db.Products.Add(product); await db.SaveChangesAsync(); }

            var po = new PurchaseOrder(company.RecId, company.DataAreaId, "PO-WF-0001", vendor.RecId, DateTime.UtcNow.Date, "USD");
            po.ReplaceLines(new[] { (product.RecId, 2m, 10m) });
            db.PurchaseOrders.Add(po);
            await db.SaveChangesAsync();

            var def = new WorkflowDefinition(company.RecId, company.DataAreaId, "PO Approval", "PurchaseOrder", "Test");
            db.WorkflowDefinitions.Add(def);
            await db.SaveChangesAsync();
            db.WorkflowSteps.Add(new WorkflowStep(def.RecId, 1, "Approval", "Administrator", WorkflowStepType.Approval));
            var assignment = new WorkflowAssignment(company.RecId, company.DataAreaId, def.RecId, "PurchaseOrder", po.OrderNumber, po.RecId, "seed");
            db.WorkflowAssignments.Add(assignment);
            await db.SaveChangesAsync();
            assignmentId = assignment.RecId;
        });

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var company = await db.Companies.SingleAsync(x => x.DataAreaId == FoundationTestData.MainCompanyCode);
            assignmentId = await db.WorkflowAssignments.Where(x => x.CompanyId == company.RecId && x.DocumentType == "PurchaseOrder").Select(x => x.RecId).FirstAsync();
        }

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);

        var idx = await client.GetAsync("/WorkflowAssignments");
        var approveToken = ExtractToken(await idx.Content.ReadAsStringAsync());
        var approve = await client.PostAsync($"/WorkflowAssignments/Approve/{assignmentId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = approveToken,
            ["comments"] = "Looks good"
        }));
        Assert.Equal(HttpStatusCode.Redirect, approve.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var assignment = await db.WorkflowAssignments.SingleAsync(x => x.RecId == assignmentId);
            Assert.Equal(WorkflowStatus.Approved, assignment.Status);
            Assert.Equal("Looks good", assignment.Comments);
            Assert.NotNull(assignment.CompletedAtUtc);
        }
    }

    private async Task SignInAndSelectCompanyAsync(HttpClient client)
    {
        var loginPage = await client.GetAsync("/Account/Login");
        var loginToken = ExtractToken(await loginPage.Content.ReadAsStringAsync());
        var loginResponse = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = loginToken,
            ["Email"] = FoundationTestData.AdminEmail,
            ["Password"] = FoundationTestData.AdminPassword,
            ["RememberMe"] = "false"
        }));
        Assert.Equal(HttpStatusCode.Redirect, loginResponse.StatusCode);

        long companyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            companyId = await db.Companies.Where(c => c.DataAreaId == FoundationTestData.MainCompanyCode).Select(c => c.RecId).SingleAsync();
        }
        var selectPage = await client.GetAsync("/Company/Select");
        var selectToken = ExtractToken(await selectPage.Content.ReadAsStringAsync());
        var selectResponse = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = companyId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["__RequestVerificationToken"] = selectToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, selectResponse.StatusCode);
    }

    private static string ExtractToken(string html)
    {
        var m = TokenRegex.Match(html);
        Assert.True(m.Success, "Anti-forgery token not found.");
        return m.Groups["token"].Value;
    }
}
