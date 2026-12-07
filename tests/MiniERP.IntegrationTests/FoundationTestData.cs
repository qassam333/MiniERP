using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Identity;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.IntegrationTests;

/// <summary>
/// Idempotent seed data shared by foundation integration tests.
/// </summary>
public static class FoundationTestData
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Admin123!";
    public const string ViewerEmail = "viewer@test.local";
    public const string ViewerPassword = "Viewer123!";
    public const string MainCompanyCode = "USMF";
    public const string ForeignCompanyCode = "DEMO";

    public static async Task EnsureSeededAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<MiniErpDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        if (!await roleManager.RoleExistsAsync("Administrator"))
            await roleManager.CreateAsync(new IdentityRole("Administrator"));
        if (!await roleManager.RoleExistsAsync("Warehouse"))
            await roleManager.CreateAsync(new IdentityRole("Warehouse"));

        var main = await db.Companies.FirstOrDefaultAsync(c => c.DataAreaId == MainCompanyCode);
        if (main is null)
        {
            main = new Company(MainCompanyCode, "Contoso Test Company", "KWD");
            db.Companies.Add(main);
        }

        var foreign = await db.Companies.FirstOrDefaultAsync(c => c.DataAreaId == ForeignCompanyCode);
        if (foreign is null)
        {
            foreign = new Company(ForeignCompanyCode, "Foreign Test Company", "USD");
            db.Companies.Add(foreign);
        }

        await db.SaveChangesAsync();

        var admin = await userManager.FindByEmailAsync(AdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                EmailConfirmed = true,
                DisplayName = "Test Administrator",
                IsActive = true
            };
            var result = await userManager.CreateAsync(admin, AdminPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, "Administrator"))
            await userManager.AddToRoleAsync(admin, "Administrator");

        if (!await db.UserCompanies.AnyAsync(x => x.UserId == admin.Id && x.CompanyId == main.RecId))
        {
            db.UserCompanies.Add(new UserCompany(admin.Id, main.RecId, isDefault: true));
            await db.SaveChangesAsync();
        }

        var viewer = await userManager.FindByEmailAsync(ViewerEmail);
        if (viewer is null)
        {
            viewer = new ApplicationUser
            {
                UserName = ViewerEmail,
                Email = ViewerEmail,
                EmailConfirmed = true,
                DisplayName = "Test Viewer",
                IsActive = true
            };
            var result = await userManager.CreateAsync(viewer, ViewerPassword);
            if (!result.Succeeded)
                throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
        }

        if (!await db.UserCompanies.AnyAsync(x => x.UserId == viewer.Id && x.CompanyId == main.RecId))
        {
            db.UserCompanies.Add(new UserCompany(viewer.Id, main.RecId, isDefault: true));
            await db.SaveChangesAsync();
        }
    }
}
