using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniERP.Domain.Entities.System;
using MiniERP.Infrastructure.Identity;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Web.Infrastructure;

public static class MiniErpWebSeeder
{
    public const string DefaultAdminEmail = "admin@minierp.local";
    public const string DefaultAdminPassword = "Admin123!";

    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<MiniErpDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        foreach (var roleName in new[] { "Administrator", "PurchasingManager", "Warehouse", "Sales", "Finance" })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole(roleName));
        }

        var company = await db.Companies.FirstOrDefaultAsync(c => c.DataAreaId == "USMF");
        if (company is null)
        {
            company = new Company("USMF", "Contoso Electronics Trading", "KWD", "Contoso Electronics Trading W.L.L.");
            db.Companies.Add(company);
            await db.SaveChangesAsync();
        }

        var admin = await userManager.FindByEmailAsync(DefaultAdminEmail);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = DefaultAdminEmail,
                Email = DefaultAdminEmail,
                EmailConfirmed = true,
                DisplayName = "System Administrator",
                DefaultCompanyId = company.RecId,
                IsActive = true
            };

            var create = await userManager.CreateAsync(admin, DefaultAdminPassword);
            if (!create.Succeeded)
                throw new InvalidOperationException("Failed to seed admin user: " + string.Join("; ", create.Errors.Select(e => e.Description)));
        }

        if (!await userManager.IsInRoleAsync(admin, "Administrator"))
            await userManager.AddToRoleAsync(admin, "Administrator");

        var assigned = await db.UserCompanies.AnyAsync(x => x.UserId == admin.Id && x.CompanyId == company.RecId);
        if (!assigned)
        {
            db.UserCompanies.Add(new UserCompany(admin.Id, company.RecId, isDefault: true));
            await db.SaveChangesAsync();
        }

        if (!await db.NumberSequences.AnyAsync(x => x.CompanyId == company.RecId))
        {
            db.NumberSequences.AddRange(
                new NumberSequence(company.RecId, company.DataAreaId, "PO", "PO-", 1, 6),
                new NumberSequence(company.RecId, company.DataAreaId, "SO", "SO-", 1, 6),
                new NumberSequence(company.RecId, company.DataAreaId, "JV", "JV-", 1, 6));
            await db.SaveChangesAsync();
        }
    }
}
