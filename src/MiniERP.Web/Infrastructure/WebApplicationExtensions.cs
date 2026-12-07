using Microsoft.AspNetCore.Identity;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Infrastructure.Identity;
using MiniERP.Infrastructure.Services;

namespace MiniERP.Web.Infrastructure;

public static class WebApplicationExtensions
{
    public static IServiceCollection AddMiniErpWeb(this IServiceCollection services)
    {
        services.AddControllersWithViews();
        services.AddHttpContextAccessor();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddIdentityCookies();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.AccessDeniedPath = "/Account/AccessDenied";
            options.SlidingExpiration = true;
        });

        services.AddAuthorization(options =>
        {
            options.AddPolicy("RequireAuthenticatedUser", policy => policy.RequireAuthenticatedUser());
        });

        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddScoped<ICurrentCompanyContext>(sp => sp.GetRequiredService<ICompanyContextService>());

        return services;
    }
}
