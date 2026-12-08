using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Entities.System;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class SalesOrderTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private readonly MiniErpWebApplicationFactory _factory;
    public SalesOrderTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task SalesOrder_FullFlow_ReserveShipInvoicePayment()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        long companyId; long customerId; long productId; long warehouseId; string dataAreaId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var company = db.Companies.Single(x => x.DataAreaId == FoundationTestData.MainCompanyCode);
            companyId = company.RecId; dataAreaId = company.DataAreaId;
            var unit = db.UnitsOfMeasure.FirstOrDefault() ?? new UnitOfMeasure("PCS", "Pieces");
            if (unit.RecId == 0) { db.UnitsOfMeasure.Add(unit); db.SaveChanges(); }
            var wh = db.Warehouses.FirstOrDefault(x => x.CompanyId == companyId);
            if (wh is null) { wh = new Warehouse(companyId, company.DataAreaId, "MAIN", "Main WH"); db.Warehouses.Add(wh); db.SaveChanges(); }
            warehouseId = wh.RecId;
            var product = db.Products.FirstOrDefault(x => x.CompanyId == companyId);
            if (product is null) { product = new Product(companyId, company.DataAreaId, "P-SO", "Sales Product", unit.RecId, ProductType.Item); db.Products.Add(product); db.SaveChanges(); }
            productId = product.RecId;
            var customer = db.Customers.FirstOrDefault(x => x.CompanyId == companyId);
            if (customer is null) { customer = new Customer(companyId, company.DataAreaId, "C-SO", "Sales Customer"); db.Customers.Add(customer); db.SaveChanges(); }
            customerId = customer.RecId;

            var svc = scope.ServiceProvider.GetRequiredService<MiniERP.Application.Common.Interfaces.IInventoryService>();
            await svc.ReceiveAsync(companyId, dataAreaId, productId, warehouseId, 10m, "Seed", null, "SEED", "seed stock");
            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);

        // Create draft SO
        var createPage = await client.GetAsync("/SalesOrders/Create");
        var token = ExtractToken(await createPage.Content.ReadAsStringAsync());
        var create = await client.PostAsync("/SalesOrders/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["CustomerId"] = customerId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["OrderDate"] = "2026-12-08",
            ["CurrencyCode"] = "KWD",
            ["DefaultWarehouseId"] = warehouseId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].ProductId"] = productId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].Quantity"] = "2",
            ["Lines[0].UnitPrice"] = "5",
            ["Lines[0].DiscountPercent"] = "0"
        }));
        Assert.Equal(HttpStatusCode.Redirect, create.StatusCode);
        var soId = long.Parse(Regex.Match(create.Headers.Location!.ToString(), @"(\d+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);

        await PostActionAsync(client, $"/SalesOrders/Submit/{soId}");
        await PostActionAsync(client, $"/SalesOrders/Approve/{soId}");

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var so = db.SalesOrders.Single(x => x.RecId == soId);
            Assert.Equal(SalesOrderStatus.Approved, so.Status);
        }

        // Reserve (HTTP action)
        var reserveRes = await PostActionAsync(client, $"/SalesOrders/Reserve/{soId}");
        Assert.Equal(HttpStatusCode.Redirect, reserveRes.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var so = db.SalesOrders.Include(x => x.Lines).Single(x => x.RecId == soId);
            Assert.Equal(SalesOrderStatus.Reserved, so.Status);
            Assert.Equal(2m, so.Lines.Single().ReservedQuantity);
        }

        // Ship
        long lineId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            lineId = db.SalesOrderLines.Single(x => x.SalesOrderId == soId).RecId;
        }
        var shipPage = await client.GetAsync($"/SalesOrders/Ship/{soId}");
        var shipToken = ExtractToken(await shipPage.Content.ReadAsStringAsync());
        var ship = await client.PostAsync($"/SalesOrders/Ship/{soId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = shipToken,
            ["SalesOrderId"] = soId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].SalesOrderLineId"] = lineId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].ProductId"] = productId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Lines[0].ShipNow"] = "2"
        }));
        Assert.Equal(HttpStatusCode.Redirect, ship.StatusCode);

        // Invoice
        var invRes = await PostActionAsync(client, $"/SalesOrders/CreateInvoice/{soId}");
        Assert.Equal(HttpStatusCode.Redirect, invRes.StatusCode);
        var invId = long.Parse(Regex.Match(invRes.Headers.Location!.ToString(), @"(\d+)").Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);

        // Payment
        var details = await client.GetAsync($"/CustomerInvoices/Details/{invId}");
        var payToken = ExtractToken(await details.Content.ReadAsStringAsync());
        var pay = await client.PostAsync($"/CustomerInvoices/RegisterPayment/{invId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = payToken,
            ["amount"] = "10"
        }));
        Assert.Equal(HttpStatusCode.Redirect, pay.StatusCode);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var so = db.SalesOrders.Include(x => x.Lines).Single(x => x.RecId == soId);
            Assert.Equal(SalesOrderStatus.Invoiced, so.Status);
            Assert.Equal(2m, so.Lines.Single().ShippedQuantity);
            Assert.Equal(2m, so.Lines.Single().InvoicedQuantity);

            var inv = db.CustomerInvoices.Include(x => x.Lines).Single(x => x.RecId == invId);
            Assert.Equal(10m, inv.TotalAmount);
            Assert.Equal(10m, inv.PaidAmount);
            Assert.Equal(CustomerInvoiceStatus.Paid, inv.Status);

            var onHand = db.InventoryOnHands.Single(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == warehouseId);
            Assert.Equal(8m, onHand.OnHandQuantity);
            Assert.Equal(0m, onHand.ReservedQuantity);
        }
    }

    private static async Task<HttpResponseMessage> PostActionAsync(HttpClient client, string url)
    {
        var id = Regex.Match(url, @"(\d+)").Groups[1].Value;
        var page = await client.GetAsync($"/SalesOrders/Details/{id}");
        var token = ExtractToken(await page.Content.ReadAsStringAsync());
        return await client.PostAsync(url, new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
    }

    private async Task SignInAndSelectCompanyAsync(HttpClient client)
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
            companyId = db.Companies.Where(c => c.DataAreaId == FoundationTestData.MainCompanyCode).Select(c => c.RecId).Single();
        }

        var selectPage = await client.GetAsync("/Company/Select");
        var selectToken = ExtractToken(await selectPage.Content.ReadAsStringAsync());
        var select = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = companyId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["__RequestVerificationToken"] = selectToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, select.StatusCode);
    }

    private static string ExtractToken(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<v>[^\"]+)\"");
        Assert.True(match.Success, "Antiforgery token not found.");
        return match.Groups["v"].Value;
    }
}
