using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.Core;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class MasterDataTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new("__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly MiniErpWebApplicationFactory _factory;
    public MasterDataTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_CanCreateCustomer_InActiveCompany_AndItIsListed()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);
        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client, "USMF");

        var createPage = await client.GetAsync("/Customers/Create");
        Assert.Equal(HttpStatusCode.OK, createPage.StatusCode);
        var token = ExtractToken(await createPage.Content.ReadAsStringAsync());

        var post = await client.PostAsync("/Customers/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["AccountNumber"] = "CUST-100",
            ["Name"] = "Integration Customer",
            ["Email"] = "cust100@example.test",
            ["CurrencyCode"] = "KWD",
            ["PaymentTermsDays"] = "30",
            ["CreditLimit"] = "1000",
            ["IsActive"] = "true",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, post.StatusCode);
        Assert.Contains("/Customers", post.Headers.Location?.ToString());

        var index = await client.GetAsync("/Customers");
        var html = await index.Content.ReadAsStringAsync();
        Assert.Contains("CUST-100", html);
        Assert.Contains("Integration Customer", html);
    }

    [Fact]
    public async Task CompanyScope_PreventsEditingForeignCompanyProduct()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);

        long foreignProductId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            var foreignCompany = await db.Companies.SingleAsync(c => c.DataAreaId == FoundationTestData.ForeignCompanyCode);
            var unit = await db.UnitsOfMeasure.FirstOrDefaultAsync();
            if (unit is null)
            {
                unit = new UnitOfMeasure("PCS", "Pieces");
                db.UnitsOfMeasure.Add(unit);
                await db.SaveChangesAsync();
            }
            var product = new Product(foreignCompany.RecId, foreignCompany.DataAreaId, "FOR-001", "Foreign Product", unit.RecId);
            db.Products.Add(product);
            await db.SaveChangesAsync();
            foreignProductId = product.RecId;
        }

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client, "USMF");

        var response = await client.GetAsync($"/Products/Edit/{foreignProductId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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
