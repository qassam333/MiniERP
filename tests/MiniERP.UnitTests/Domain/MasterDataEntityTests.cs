using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.Inventory;
using MiniERP.Domain.Enums;

namespace MiniERP.UnitTests.Domain;

public class MasterDataEntityTests
{
    [Fact]
    public void Product_NormalizesNumber_AndRejectsNegativePrices()
    {
        var product = new Product(1, "usmf", " lap-001 ", "Laptop", 10, ProductType.Item);
        product.Update(" lap-001 ", " Laptop ", " desc ", 5, 10, "kwd", 100m, 50m, true);

        Assert.Equal("LAP-001", product.ProductNumber);
        Assert.Equal("Laptop", product.Name);
        Assert.Equal("KWD", product.DefaultCurrencyCode);
        Assert.Equal(1, product.CompanyId);
        Assert.Equal("USMF", product.DataAreaId);

        Assert.Throws<ArgumentOutOfRangeException>(() => product.Update("LAP-001", "Laptop", null, null, 10, "KWD", -1m, 0m, true));
    }

    [Fact]
    public void Customer_And_Vendor_RequireAccountNumberAndName()
    {
        Assert.Throws<ArgumentException>(() => new Customer(1, "USMF", "", "Name"));
        Assert.Throws<ArgumentException>(() => new Vendor(1, "USMF", "V-1", ""));

        var customer = new Customer(1, "USMF", "cust-1", "Acme");
        customer.Update("cust-1", "Acme", "John", "a@b.com", "123", "usd", 30, 1000m, true);
        Assert.Equal("CUST-1", customer.AccountNumber);
        Assert.Equal("USD", customer.CurrencyCode);
    }

    [Fact]
    public void Warehouse_And_Location_NormalizeCodes()
    {
        var wh = new Warehouse(1, "usmf", " main ", "Main");
        Assert.Equal("MAIN", wh.WarehouseCode);
        Assert.Equal("USMF", wh.DataAreaId);

        var loc = new Location(1, "USMF", wh.RecId == 0 ? 1 : wh.RecId, "a-01", "Aisle 1");
        Assert.Equal("A-01", loc.LocationCode);
        Assert.Throws<ArgumentException>(() => new Location(1, "USMF", 0, "A-01", "Aisle"));
    }
}
