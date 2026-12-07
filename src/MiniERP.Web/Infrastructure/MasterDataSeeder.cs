using Microsoft.EntityFrameworkCore;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Infrastructure.Persistence;

namespace MiniERP.Web.Infrastructure;

public static class MasterDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<MiniErpDbContext>();
        var company = await db.Companies.OrderBy(x => x.RecId).FirstOrDefaultAsync();
        if (company is null) return;

        // Global units (shared across companies).
        if (!await db.UnitsOfMeasure.AnyAsync())
        {
            db.UnitsOfMeasure.AddRange(
                new UnitOfMeasure("PCS", "Pieces"),
                new UnitOfMeasure("EA", "Each"),
                new UnitOfMeasure("KG", "Kilogram"),
                new UnitOfMeasure("BOX", "Box"));
            await db.SaveChangesAsync();
        }

        // Company-scoped demo master data (only for the default company, only if missing).
        if (company.DataAreaId != "USMF") return;

        var pcs = await db.UnitsOfMeasure.FirstAsync(x => x.Code == "PCS");

        if (!await db.ProductCategories.AnyAsync(x => x.CompanyId == company.RecId))
        {
            db.ProductCategories.AddRange(
                new ProductCategory(company.RecId, company.DataAreaId, "ELEC", "Electronics"),
                new ProductCategory(company.RecId, company.DataAreaId, "ACC", "Accessories"));
            await db.SaveChangesAsync();
        }

        var electronics = await db.ProductCategories.FirstAsync(x => x.CompanyId == company.RecId && x.Code == "ELEC");

        if (!await db.Products.AnyAsync(x => x.CompanyId == company.RecId))
        {
            var laptop = new Product(company.RecId, company.DataAreaId, "LAPTOP-001", "Business Laptop 14\"", pcs.RecId);
            laptop.Update("LAPTOP-001", "Business Laptop 14\"", "Standard issue business laptop", electronics.RecId, pcs.RecId, company.DefaultCurrencyCode, 450m, 300m, true);
            var mouse = new Product(company.RecId, company.DataAreaId, "MOUSE-001", "Wireless Mouse", pcs.RecId);
            mouse.Update("MOUSE-001", "Wireless Mouse", "Wireless optical mouse", electronics.RecId, pcs.RecId, company.DefaultCurrencyCode, 15m, 7m, true);
            db.Products.AddRange(laptop, mouse);
            await db.SaveChangesAsync();
        }

        if (!await db.Customers.AnyAsync(x => x.CompanyId == company.RecId))
        {
            var c = new Customer(company.RecId, company.DataAreaId, "CUST-001", "Gulf Retail Co.");
            c.Update("CUST-001", "Gulf Retail Co.", "Sales Desk", "sales@gulfretail.local", "+965-0000-0001", company.DefaultCurrencyCode, 30, 5000m, true);
            db.Customers.Add(c);
            await db.SaveChangesAsync();
        }

        if (!await db.Vendors.AnyAsync(x => x.CompanyId == company.RecId))
        {
            var v = new Vendor(company.RecId, company.DataAreaId, "VEND-001", "Northwind Supplies");
            v.Update("VEND-001", "Northwind Supplies", "Account Manager", "sales@northwind.local", "+965-0000-0002", company.DefaultCurrencyCode, 30, true);
            db.Vendors.Add(v);
            await db.SaveChangesAsync();
        }

        if (!await db.Warehouses.AnyAsync(x => x.CompanyId == company.RecId))
        {
            db.Warehouses.AddRange(
                new Warehouse(company.RecId, company.DataAreaId, "MAIN", "Main Warehouse"),
                new Warehouse(company.RecId, company.DataAreaId, "RETAIL", "Retail Store"));
            await db.SaveChangesAsync();
        }

        var mainWh = await db.Warehouses.FirstAsync(x => x.CompanyId == company.RecId && x.WarehouseCode == "MAIN");
        if (!await db.Locations.AnyAsync(x => x.CompanyId == company.RecId && x.WarehouseId == mainWh.RecId))
        {
            db.Locations.AddRange(
                new Location(company.RecId, company.DataAreaId, mainWh.RecId, "A-01", "Aisle A / Bay 01"),
                new Location(company.RecId, company.DataAreaId, mainWh.RecId, "B-01", "Aisle B / Bay 01"));
            await db.SaveChangesAsync();
        }
    }
}
