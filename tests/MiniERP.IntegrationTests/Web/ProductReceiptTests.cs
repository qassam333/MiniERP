using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Entities.Procurement;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class ProductReceiptTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new("__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly MiniErpWebApplicationFactory _factory;
    public ProductReceiptTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_CanPostPartialProductReceipt_AndPoBecomesPartiallyReceived()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        var (poId, poLineId, warehouseId) = await EnsureConfirmedPoAsync();

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client, "USMF");

        var createPage = await client.GetAsync($"/ProductReceipts/Create?purchaseOrderId={poId}");
        Assert.Equal(HttpStatusCode.OK, createPage.StatusCode);
        var token = ExtractToken(await createPage.Content.ReadAsStringAsync());

        var post = await client.PostAsync("/ProductReceipts/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["PurchaseOrderId"] = poId.ToString(),
            ["ReceiptDate"] = "2026-12-08",
            ["WarehouseId"] = warehouseId.ToString(),
            ["Notes"] = "Partial receipt",
            ["Lines[0].PurchaseOrderLineId"] = poLineId.ToString(),
            ["Lines[0].ProductId"] = "0",
            ["Lines[0].ReceiveNow"] = "3",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        Assert.Contains("/ProductReceipts/Details/", post.Headers.Location?.ToString());

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var po = await db.PurchaseOrders.Include(x => x.Lines).SingleAsync(x => x.RecId == poId);
            Assert.Equal(PurchaseOrderStatus.PartiallyReceived, po.Status);
            Assert.Equal(3m, po.Lines.Single().ReceivedQuantity);

            var receipt = await db.ProductReceipts.Include(x => x.Lines).SingleAsync(x => x.PurchaseOrderId == poId);
            Assert.Equal("Partial receipt", receipt.Notes);
            Assert.Single(receipt.Lines);
            Assert.Equal(3m, receipt.Lines.Single().Quantity);
        }
    }

    [Fact]
    public async Task CompanyScope_PreventsViewingForeignCompanyReceipt()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        long foreignReceiptId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var foreignCompany = await db.Companies.SingleAsync(c => c.DataAreaId == FoundationTestData.ForeignCompanyCode);
            var vendor = new Vendor(foreignCompany.RecId, foreignCompany.DataAreaId, "FV-GRN", "Foreign Vendor");
            var wh = new Warehouse(foreignCompany.RecId, foreignCompany.DataAreaId, "FWH", "Foreign WH");
            db.Vendors.Add(vendor); db.Warehouses.Add(wh); await db.SaveChangesAsync();
            var po = new PurchaseOrder(foreignCompany.RecId, foreignCompany.DataAreaId, "PO-FRN-2", vendor.RecId, DateTime.UtcNow.Date, "KWD");
            db.PurchaseOrders.Add(po); await db.SaveChangesAsync();
            var receipt = new ProductReceipt(foreignCompany.RecId, foreignCompany.DataAreaId, "GRN-FRN-1", po.RecId, vendor.RecId, DateTime.UtcNow.Date, wh.RecId, null);
            db.ProductReceipts.Add(receipt); await db.SaveChangesAsync();
            foreignReceiptId = receipt.RecId;
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client, "USMF");

        var response = await client.GetAsync($"/ProductReceipts/Details/{foreignReceiptId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<(long poId, long poLineId, long warehouseId)> EnsureConfirmedPoAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
        var company = await db.Companies.SingleAsync(c => c.DataAreaId == "USMF");

        var vendor = await db.Vendors.FirstOrDefaultAsync(v => v.CompanyId == company.RecId);
        if (vendor is null) { vendor = new Vendor(company.RecId, company.DataAreaId, "V-GRN", "Vendor"); db.Vendors.Add(vendor); await db.SaveChangesAsync(); }

        var unit = await db.UnitsOfMeasure.FirstOrDefaultAsync();
        if (unit is null) { unit = new UnitOfMeasure("PCS", "Pieces"); db.UnitsOfMeasure.Add(unit); await db.SaveChangesAsync(); }

        var product = await db.Products.FirstOrDefaultAsync(p => p.CompanyId == company.RecId);
        if (product is null) { product = new Product(company.RecId, company.DataAreaId, "P-GRN", "Product", unit.RecId, ProductType.Item); db.Products.Add(product); await db.SaveChangesAsync(); }

        var wh = await db.Warehouses.FirstOrDefaultAsync(w => w.CompanyId == company.RecId);
        if (wh is null) { wh = new Warehouse(company.RecId, company.DataAreaId, "WH1", "Main WH"); db.Warehouses.Add(wh); await db.SaveChangesAsync(); }

        var po = new PurchaseOrder(company.RecId, company.DataAreaId, "PO-GRN-001", vendor.RecId, DateTime.UtcNow.Date, "KWD");
        po.ReplaceLines(new[] { (product.RecId, 10m, 5m) });
        po.Submit(); po.Approve(); po.Confirm();
        db.PurchaseOrders.Add(po);
        await db.SaveChangesAsync();
        return (po.RecId, po.Lines.Single().RecId, wh.RecId);
    }

    private async Task SignInAndSelectCompanyAsync(HttpClient client, string dataAreaId)
    {
        var loginPage = await client.GetAsync("/Account/Login");
        var loginToken = ExtractToken(await loginPage.Content.ReadAsStringAsync());
        var login = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = FoundationTestData.AdminEmail,
            ["Password"] = FoundationTestData.AdminPassword,
            ["RememberMe"] = "false",
            ["__RequestVerificationToken"] = loginToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);

        long companyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            companyId = await db.Companies.Where(c => c.DataAreaId == dataAreaId).Select(c => c.RecId).SingleAsync();
        }

        var selectPage = await client.GetAsync("/Company/Select");
        var selectToken = ExtractToken(await selectPage.Content.ReadAsStringAsync());
        var select = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = companyId.ToString(),
            ["__RequestVerificationToken"] = selectToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, select.StatusCode);
    }

    private static string ExtractToken(string html)
    {
        var match = TokenRegex.Match(html);
        Assert.True(match.Success, "Anti-forgery token was not rendered in the page.");
        return match.Groups["token"].Value;
    }
}
