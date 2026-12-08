using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class ReportsTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new("__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private readonly MiniErpWebApplicationFactory _factory;
    public ReportsTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task Admin_CanViewDashboard_AndExportInventoryValuationCsv()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);

        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        await SignInAndSelectCompanyAsync(client);

        var dashboard = await client.GetAsync("/Reports/Dashboard");
        Assert.Equal(HttpStatusCode.OK, dashboard.StatusCode);
        var html = await dashboard.Content.ReadAsStringAsync();
        Assert.Contains("Inventory value", html);
        Assert.Contains("Purchase orders by status", html);

        var valuation = await client.GetAsync("/Reports/InventoryValuation");
        Assert.Equal(HttpStatusCode.OK, valuation.StatusCode);

        var csv = await client.GetAsync("/Reports/ExportInventoryValuation");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Equal("text/csv", csv.Content.Headers.ContentType?.MediaType);
        var text = await csv.Content.ReadAsStringAsync();
        Assert.Contains("Product,Name,Warehouse", text);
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
