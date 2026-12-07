using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Infrastructure.Auditing;
using MiniERP.Infrastructure.Identity;
using MiniERP.Infrastructure.Persistence;
using MiniERP.Infrastructure.Services;

namespace MiniERP.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=MiniERP;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";

        services.AddScoped<AuditingSaveChangesInterceptor>();
        services.AddDbContext<MiniErpDbContext>((sp, options) =>
        {
            options.UseSqlServer(connectionString);
            options.AddInterceptors(sp.GetRequiredService<AuditingSaveChangesInterceptor>());
        });

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<MiniErpDbContext>()
            .AddSignInManager();

        services.AddScoped<IDateTime, SystemDateTime>();
        services.AddScoped<ICompanyContextService, CompanyContextService>();
        services.AddScoped<INumberSequenceService, NumberSequenceService>();
        services.AddScoped<IInventoryService, InventoryService>();

        return services;
    }
}

