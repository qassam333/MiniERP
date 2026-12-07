using Microsoft.EntityFrameworkCore;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Web.Infrastructure;

namespace MiniERP.Web;

public static class WebAppBootstrap
{
    public static async Task InitializeDatabaseAsync(WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MiniErpDbContext>();

        if (app.Environment.EnvironmentName == "Testing")
        {
            await db.Database.EnsureCreatedAsync();
            return;
        }

        if (!app.Environment.IsDevelopment())
            return;

        await db.Database.MigrateAsync();
        await MiniErpWebSeeder.SeedAsync(scope.ServiceProvider);
        await MasterDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}
