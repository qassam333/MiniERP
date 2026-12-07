using MiniERP.Domain.Entities.System;

namespace MiniERP.UnitTests.Domain;

public class NumberSequenceTests
{
    [Fact]
    public void AllocateNext_IncrementsAndFormats()
    {
        var seq = new NumberSequence(companyId: 1, dataAreaId: "USMF", sequenceCode: "PO", prefix: "PO-", nextNumber: 1, numberPadding: 6);

        var first = seq.AllocateNext();
        var second = seq.AllocateNext();

        Assert.Equal("PO-000001", first);
        Assert.Equal("PO-000002", second);
    }
}

public class CompanyTests
{
    [Fact]
    public void Constructor_NormalizesDataAreaIdAndCurrency()
    {
        var company = new Company("usmf", "Contoso", "kwd");

        Assert.Equal("USMF", company.DataAreaId);
        Assert.Equal("KWD", company.DefaultCurrencyCode);
        Assert.Equal("Contoso", company.Name);
    }
}
