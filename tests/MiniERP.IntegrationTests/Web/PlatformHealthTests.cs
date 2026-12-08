using System.Net;

namespace MiniERP.IntegrationTests.Web;

public sealed class PlatformHealthTests : IClassFixture<MiniErpWebApplicationFactory>
{
    private readonly MiniErpWebApplicationFactory _factory;
    public PlatformHealthTests(MiniErpWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task HealthEndpoint_IsAnonymousAndHealthy_AndSecurityHeadersArePresent()
    {
        var client = _factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var health = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        var body = await health.Content.ReadAsStringAsync();
        Assert.Contains("Healthy", body);
        Assert.True(health.Headers.TryGetValues("X-Content-Type-Options", out var values));
        Assert.Contains("nosniff", values!);

        var login = await client.GetAsync("/Account/Login");
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.True(login.Headers.TryGetValues("X-Frame-Options", out var frameValues));
        Assert.Contains("DENY", frameValues!);
    }
}
