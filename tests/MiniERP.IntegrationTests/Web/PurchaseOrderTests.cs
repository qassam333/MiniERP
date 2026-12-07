using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class PurchaseOrderTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new("__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly MiniErpWebApplicationFactory _factory;
    public PurchaseOrderTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_CanCreateDraftPurchaseOrder_AndItIsListed()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        var (vendorId, productId) = await EnsureUsmfVendorAndProductAsync();

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client, "USMF");

        var createPage = await client.GetAsync("/PurchaseOrders/Create");
        Assert.Equal(HttpStatusCode.OK, createPage.StatusCode);
        var token = ExtractToken(await createPage.Content.ReadAsStringAsync());

        var post = await client.PostAsync("/PurchaseOrders/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["VendorId"] = vendorId.ToString(),
            ["OrderDate"] = "2026-12-08",
            ["CurrencyCode"] = "KWD",
            ["Notes"] = "Integration PO",
            ["Lines[0].ProductId"] = productId.ToString(),
            ["Lines[0].Quantity"] = "2",
            ["Lines[0].UnitPrice"] = "10.50",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        var location = post.Headers.Location?.ToString();
        Assert.Contains("/PurchaseOrders/Details/", location);

        var details = await client.GetAsync(location);
        var detailsHtml = await details.Content.ReadAsStringAsync();
        Assert.Contains("Integration PO", detailsHtml);
        Assert.Contains("PO-", detailsHtml);
        Assert.Contains("21.00", detailsHtml);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var po = await db.PurchaseOrders.Include(x => x.Lines).OrderByDescending(x => x.RecId).FirstAsync();
            Assert.Equal(PurchaseOrderStatus.Draft, po.Status);
            Assert.Equal(21.00m, po.TotalAmount);
            Assert.Single(po.Lines);
        }
    }

    [Fact]
    public async Task CompanyScope_PreventsViewingForeignCompanyPurchaseOrder()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        long foreignPoId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var foreignCompany = await db.Companies.SingleAsync(c => c.DataAreaId == FoundationTestData.ForeignCompanyCode);
            var vendor = new Vendor(foreignCompany.RecId, foreignCompany.DataAreaId, "FV-1", "Foreign Vendor");
            db.Vendors.Add(vendor);
            await db.SaveChangesAsync();
            var po = new MiniERP.Domain.Entities.Procurement.PurchaseOrder(foreignCompany.RecId, foreignCompany.DataAreaId, "PO-FRN-1", vendor.RecId, DateTime.UtcNow.Date, "KWD");
            db.PurchaseOrders.Add(po);
            await db.SaveChangesAsync();
            foreignPoId = po.RecId;
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client, "USMF");

        var response = await client.GetAsync($"/PurchaseOrders/Details/{foreignPoId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<(long vendorId, long productId)> EnsureUsmfVendorAndProductAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
        var company = await db.Companies.SingleAsync(c => c.DataAreaId == "USMF");

        var vendor = await db.Vendors.FirstOrDefaultAsync(v => v.CompanyId == company.RecId);
        if (vendor is null)
        {
            vendor = new Vendor(company.RecId, company.DataAreaId, "V-100", "Test Vendor");
            db.Vendors.Add(vendor);
            await db.SaveChangesAsync();
        }

        var unit = await db.UnitsOfMeasure.FirstOrDefaultAsync();
        if (unit is null)
        {
            unit = new UnitOfMeasure("PCS", "Pieces");
            db.UnitsOfMeasure.Add(unit);
            await db.SaveChangesAsync();
        }

        var product = await db.Products.FirstOrDefaultAsync(p => p.CompanyId == company.RecId);
        if (product is null)
        {
            product = new Product(company.RecId, company.DataAreaId, "P-100", "Test Product", unit.RecId, ProductType.Item);
            db.Products.Add(product);
            await db.SaveChangesAsync();
        }

        return (vendor.RecId, product.RecId);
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
