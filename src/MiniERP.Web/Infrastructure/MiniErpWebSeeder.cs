using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MiniERP.Application.Common.Security;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.System;
using MiniERP.Domain.Entities.Finance;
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

        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
                await roleManager.CreateAsync(new IdentityRole(roleName));
        }

        await SeedAdministratorPermissionsAsync(roleManager);
        await SeedCurrenciesAsync(db);
        await SeedSettingsAsync(db);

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

        if (!await userManager.IsInRoleAsync(admin, AppRoles.Administrator))
            await userManager.AddToRoleAsync(admin, AppRoles.Administrator);

        var assigned = await db.UserCompanies.AnyAsync(x => x.UserId == admin.Id && x.CompanyId == company.RecId);
        if (!assigned)
        {
            db.UserCompanies.Add(new UserCompany(admin.Id, company.RecId, isDefault: true));
            await db.SaveChangesAsync();
        }

        var existingSeq = await db.NumberSequences.Where(x => x.CompanyId == company.RecId).Select(x => x.SequenceCode).ToListAsync();
        var required = new[] { ("PO", "PO-"), ("GRN", "GRN-"), ("VI", "VI-"), ("SO", "SO-"), ("CI", "CI-"), ("JV", "JV-") };
        foreach (var (code, prefix) in required)
        {
            if (!existingSeq.Contains(code, StringComparer.OrdinalIgnoreCase))
                db.NumberSequences.Add(new NumberSequence(company.RecId, company.DataAreaId, code, prefix, 1, 6));
        }
        if (db.ChangeTracker.HasChanges())
            await db.SaveChangesAsync();
    }

    private static async Task SeedAdministratorPermissionsAsync(RoleManager<IdentityRole> roleManager)
    {
        var administrator = await roleManager.FindByNameAsync(AppRoles.Administrator);
        if (administrator is null) return;

        var existing = (await roleManager.GetClaimsAsync(administrator))
            .Where(c => c.Type == Permissions.ClaimType)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var permission in Permissions.All)
        {
            if (!existing.Contains(permission.Value))
                await roleManager.AddClaimAsync(administrator, new Claim(Permissions.ClaimType, permission.Value));
        }
    }

    private static async Task SeedCurrenciesAsync(MiniErpDbContext db)
    {
        if (await db.Currencies.AnyAsync()) return;

        db.Currencies.AddRange(
            new Currency("KWD", "Kuwaiti Dinar", "KD", 3, isBaseCurrency: true),
            new Currency("USD", "US Dollar", "$", 2),
            new Currency("EUR", "Euro", "?", 2));
        await db.SaveChangesAsync();
    }

    private static async Task SeedSettingsAsync(MiniErpDbContext db)
    {
        if (await db.ApplicationSettings.AnyAsync()) return;

        db.ApplicationSettings.AddRange(
            new ApplicationSetting("System.SupportEmail", "support@minierp.local", "Contact address shown to users."),
            new ApplicationSetting("System.DateFormat", "yyyy-MM-dd", "Default display date format."));
        await db.SaveChangesAsync();
    }
}

