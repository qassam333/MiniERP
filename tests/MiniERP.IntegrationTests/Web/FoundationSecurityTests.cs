using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests.Web;

public sealed class FoundationSecurityTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private static readonly Regex TokenRegex = new(
        "__RequestVerificationToken[^>]*value=\"(?<token>[^\"]+)\"",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly MiniErpWebApplicationFactory _factory;

    public FoundationSecurityTests(MiniErpWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Administrator_CanSignIn_AndOpenSystemAdministrationScreens()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await SignInAsync(client, FoundationTestData.AdminEmail, FoundationTestData.AdminPassword);
        await SelectCompanyAsync(client, FoundationTestData.MainCompanyCode);

        foreach (var path in new[] { "/", "/Companies", "/Users", "/Roles", "/NumberSequences", "/Currencies", "/Settings", "/AuditLogs" })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task UserWithoutPermission_IsDeniedSystemScreens()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await SignInAsync(client, FoundationTestData.ViewerEmail, FoundationTestData.ViewerPassword);

        var response = await client.GetAsync("/Companies");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/AccessDenied", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task SwitchingToUnassignedCompany_IsRejected_AndActiveCompanyIsUnchanged()
    {
        await _factory.SeedAsync(FoundationTestData.EnsureSeededAsync);

        using var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        await SignInAsync(client, FoundationTestData.ViewerEmail, FoundationTestData.ViewerPassword);

        long mainCompanyId;
        long foreignCompanyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            mainCompanyId = await db.Companies
                .Where(c => c.DataAreaId == FoundationTestData.MainCompanyCode)
                .Select(c => c.RecId)
                .SingleAsync();
            foreignCompanyId = await db.Companies
                .Where(c => c.DataAreaId == FoundationTestData.ForeignCompanyCode)
                .Select(c => c.RecId)
                .SingleAsync();
        }

        // Select the assigned company first.
        var selectPage = await client.GetAsync("/Company/Select");
        var selectHtml = await selectPage.Content.ReadAsStringAsync();
        var token = ExtractToken(selectHtml);

        var selectMain = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = mainCompanyId.ToString(),
            ["__RequestVerificationToken"] = token
        }));
        Assert.Equal(HttpStatusCode.Redirect, selectMain.StatusCode);

        // Attempting to switch to an unassigned company is rejected server-side.
        selectPage = await client.GetAsync("/Company/Select");
        selectHtml = await selectPage.Content.ReadAsStringAsync();
        token = ExtractToken(selectHtml);

        var post = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = foreignCompanyId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.OK, post.StatusCode);
        Assert.Contains("do not have access", await post.Content.ReadAsStringAsync());

        // The dashboard still reports the originally assigned company.
        var dashboard = await client.GetAsync("/");
        var html = await dashboard.Content.ReadAsStringAsync();
        Assert.Contains("Contoso Test Company", html);
        Assert.DoesNotContain("Foreign Test Company", html);
    }

    private static async Task SignInAsync(HttpClient client, string email, string password)
    {
        var loginPage = await client.GetAsync("/Account/Login");
        loginPage.EnsureSuccessStatusCode();
        var token = ExtractToken(await loginPage.Content.ReadAsStringAsync());

        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Email"] = email,
            ["Password"] = password,
            ["RememberMe"] = "false",
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private async Task SelectCompanyAsync(HttpClient client, string dataAreaId)
    {
        long companyId;
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();
            companyId = await db.Companies.Where(c => c.DataAreaId == dataAreaId).Select(c => c.RecId).SingleAsync();
        }

        var selectPage = await client.GetAsync("/Company/Select");
        var token = ExtractToken(await selectPage.Content.ReadAsStringAsync());
        var response = await client.PostAsync("/Company/Select", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["SelectedCompanyId"] = companyId.ToString(),
            ["__RequestVerificationToken"] = token
        }));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    private static string ExtractToken(string html)
    {
        var match = TokenRegex.Match(html);
        Assert.True(match.Success, "Anti-forgery token was not rendered in the page.");
        return match.Groups["token"].Value;
    }
}
