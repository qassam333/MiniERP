using System.Net;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Entities.System;
using MiniERP.Domain.Enums;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class InventoryTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private readonly MiniErpWebApplicationFactory _factory;
    public InventoryTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task OnHand_ReturnsOk_ForPermittedUser()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);
        var res = await client.GetAsync("/Inventory/OnHand");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var html = await res.Content.ReadAsStringAsync();
        Assert.Contains("On-hand inventory", html);
    }

    [Fact]
    public async Task Adjustment_PostsTransaction_AndUpdatesOnHand()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        long companyId; long productId; long warehouseId;
        decimal before = 0m;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            companyId = db.Companies.Single(x => x.DataAreaId == FoundationTestData.MainCompanyCode).RecId;
            (productId, warehouseId) = EnsureProductAndWarehouse(db, companyId);
            before = db.InventoryOnHands.Where(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == warehouseId).Select(x => x.OnHandQuantity).FirstOrDefault();
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);

        var get = await client.GetAsync("/Inventory/Adjust");
        var token = ExtractToken(await get.Content.ReadAsStringAsync());
        var post = await client.PostAsync("/Inventory/Adjust", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["ProductId"] = productId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["WarehouseId"] = warehouseId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["DeltaQuantity"] = "5",
            ["Reason"] = "Count correction",
            ["ReferenceNumber"] = "ADJ-1"
        }));

        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);

        using var scope2 = _factory.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<MiniErpDbContext>();
        var onHand = db2.InventoryOnHands.Single(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == warehouseId);
        Assert.Equal(before + 5m, onHand.OnHandQuantity);
        Assert.Contains(db2.InventoryTransactions, t => t.CompanyId == companyId && t.ProductId == productId && t.Quantity == 5m && t.ReferenceType == "Adjustment");
    }

    [Fact]
    public async Task Transfer_MovesQuantityBetweenWarehouses()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        long companyId; long productId; long fromWh; long toWh;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            companyId = db.Companies.Single(x => x.DataAreaId == FoundationTestData.MainCompanyCode).RecId;
            (productId, fromWh) = EnsureProductAndWarehouse(db, companyId);
            toWh = EnsureSecondWarehouse(db, companyId);

            var svc = scope.ServiceProvider.GetRequiredService<MiniERP.Application.Common.Interfaces.IInventoryService>();
            await svc.AdjustAsync(companyId, FoundationTestData.MainCompanyCode, productId, fromWh, 10m, "seed", "SEED");
            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);

        var get = await client.GetAsync("/Inventory/Transfer");
        var token = ExtractToken(await get.Content.ReadAsStringAsync());
        var post = await client.PostAsync("/Inventory/Transfer", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["ProductId"] = productId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["FromWarehouseId"] = fromWh.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["ToWarehouseId"] = toWh.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Quantity"] = "4",
            ["ReferenceNumber"] = "TR-1"
        }));

        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);

        using var scope2 = _factory.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<MiniErpDbContext>();
        var src = db2.InventoryOnHands.Single(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == fromWh);
        var dst = db2.InventoryOnHands.Single(x => x.CompanyId == companyId && x.ProductId == productId && x.WarehouseId == toWh);
        Assert.Equal(6m, src.OnHandQuantity);
        Assert.Equal(4m, dst.OnHandQuantity);
    }

    [Fact]
    public async Task OnHand_IsCompanyScoped_DoesNotLeakOtherCompany()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var other = new Company("OTH1", "Other Co", "USD");
            db.Companies.Add(other);
            await db.SaveChangesAsync();
            var unitId = EnsureUnit(db);
            var wh = new Warehouse(other.RecId, "OTH1", "WH1", "Other WH");
            var pr = new Product(other.RecId, "OTH1", "P-OTH", "Other Prod", unitId, ProductType.Item);
            db.Warehouses.Add(wh); db.Products.Add(pr);
            await db.SaveChangesAsync();
            var oh = new InventoryOnHand(other.RecId, "OTH1", pr.RecId, wh.RecId, null);
            oh.ApplyQuantityDelta(9m);
            db.InventoryOnHands.Add(oh);
            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);
        var res = await client.GetAsync("/Inventory/OnHand");
        var html = await res.Content.ReadAsStringAsync();
        Assert.Contains("On-hand inventory", html);
        Assert.DoesNotContain("Other Prod", html);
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

    private static (long productId, long warehouseId) EnsureProductAndWarehouse(MiniErpDbContext db, long companyId)
    {
        var warehouse = db.Warehouses.FirstOrDefault(w => w.CompanyId == companyId);
        if (warehouse is null)
        {
            warehouse = new Warehouse(companyId, FoundationTestData.MainCompanyCode, "WH1", "Main WH");
            db.Warehouses.Add(warehouse);
            db.SaveChanges();
        }

        var product = db.Products.FirstOrDefault(p => p.CompanyId == companyId);
        if (product is null)
        {
            var unitId = EnsureUnit(db);
            product = new Product(companyId, FoundationTestData.MainCompanyCode, "P-INV", "Inventory Product", unitId, ProductType.Item);
            db.Products.Add(product);
            db.SaveChanges();
        }

        return (product.RecId, warehouse.RecId);
    }

    private static long EnsureSecondWarehouse(MiniErpDbContext db, long companyId)
    {
        var ids = db.Warehouses.Where(w => w.CompanyId == companyId).OrderBy(w => w.RecId).Select(w => w.RecId).ToList();
        if (ids.Count >= 2) return ids[1];
        var wh2 = new Warehouse(companyId, FoundationTestData.MainCompanyCode, "WH2", "Second WH");
        db.Warehouses.Add(wh2);
        db.SaveChanges();
        return wh2.RecId;
    }

    private static long EnsureUnit(MiniErpDbContext db)
    {
        var unit = db.UnitsOfMeasure.FirstOrDefault();
        if (unit is not null) return unit.RecId;
        unit = new UnitOfMeasure("PCS", "Pieces");
        db.UnitsOfMeasure.Add(unit);
        db.SaveChanges();
        return unit.RecId;
    }

    private static string ExtractToken(string html)
    {
        var match = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<v>[^\"]+)\"");
        Assert.True(match.Success, "Antiforgery token not found.");
        return match.Groups["v"].Value;
    }
}
