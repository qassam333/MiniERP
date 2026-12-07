using Microsoft.AspNetCore.Identity;
using MiniERP.Application.Common.Interfaces;
using MiniERP.Application.Common.Security;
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

            // Every permission gets a policy. The Administrator role implicitly holds all
            // permissions; other roles receive them through role claims assigned in the UI.
            foreach (var permission in Permissions.All)
            {
                options.AddPolicy(Permissions.GetPolicyName(permission.Value), policy =>
                    policy.RequireAssertion(context =>
                        context.User.IsInRole(AppRoles.Administrator) ||
                        context.User.HasClaim(Permissions.ClaimType, permission.Value)));
            }
        });

        services.AddScoped<ICurrentUserContext, CurrentUserContext>();
        services.AddScoped<ICurrentCompanyContext>(sp => sp.GetRequiredService<ICompanyContextService>());

        return services;
    }
}
