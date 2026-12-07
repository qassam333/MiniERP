using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MiniERP.IntegrationTests.Web;

public class HomePageTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private readonly MiniErpWebApplicationFactory _factory;

    public HomePageTests(MiniErpWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Home_Index_RedirectsToLogin_WhenNotAuthenticated()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var response = await client.GetAsync("/");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/Login", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Login_Page_ReturnsSuccess()
    {
        using var client = _factory.CreateClient();
        var response = await client.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("Sign in", html);
    }
}
