using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests;

public sealed class MiniErpWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "MiniERP_Tests_" + Guid.NewGuid().ToString("N");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<MiniErpDbContext>>();
            var optionsConfigs = services
                .Where(d => d.ServiceType.IsGenericType &&
                            d.ServiceType.Name.Contains("DbContextOptionsConfiguration", StringComparison.Ordinal))
                .ToList();
            foreach (var d in optionsConfigs)
                services.Remove(d);

            services.AddDbContext<MiniErpDbContext>(options =>
                options.UseInMemoryDatabase(_dbName));
        });
    }

    /// <summary>
    /// Runs a seeding action against the test host's service provider, starting the host if needed.
    /// </summary>
    public async Task SeedAsync(Func<IServiceProvider, Task> seed)
    {
        using var scope = Services.CreateScope();
        await seed(scope.ServiceProvider);
    }
}
