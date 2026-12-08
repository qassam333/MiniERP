using Microsoft.EntityFrameworkCore;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Web.Infrastructure;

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

        var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", app.Environment.IsDevelopment());
        if (!autoMigrate)
            return;

        await db.Database.MigrateAsync();
        await MiniErpWebSeeder.SeedAsync(scope.ServiceProvider);
        await MasterDataSeeder.SeedAsync(scope.ServiceProvider);
    }
}
