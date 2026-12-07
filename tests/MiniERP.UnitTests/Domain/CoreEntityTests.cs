using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.System;

namespace MiniERP.UnitTests.Domain;

public class CoreEntityTests
{
    [Fact]
    public void Currency_NormalizesCode_AndValidatesDecimalPlaces()
    {
        var currency = new Currency("usd", "US Dollar", "$", 2);

        Assert.Equal("USD", currency.Code);
        Assert.Equal(2, currency.DecimalPlaces);
        Assert.True(currency.IsActive);
        Assert.False(currency.IsBaseCurrency);

        Assert.Throws<ArgumentOutOfRangeException>(() => new Currency("USD", "US Dollar", "$", 12));
    }

    [Fact]
    public void ApplicationSetting_RequiresKey_AndTrimsValues()
    {
        var setting = new ApplicationSetting("  System.SupportEmail  ", " support@example.com ", " Contact ");

        Assert.Equal("System.SupportEmail", setting.Key);
        Assert.Equal("support@example.com", setting.Value.Trim());
        Assert.Equal("Contact", setting.Description);

        Assert.Throws<ArgumentException>(() => new ApplicationSetting(" ", "value"));
    }
}
