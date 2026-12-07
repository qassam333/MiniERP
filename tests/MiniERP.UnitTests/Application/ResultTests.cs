using MiniERP.Application.Common.Models;

namespace MiniERP.UnitTests.Application;

public class ResultTests
{
    [Fact]
    public void Ok_ReturnsSucceeded()
    {
        var result = Result.Ok();

        Assert.True(result.Succeeded);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Fail_ReturnsErrors()
    {
        var result = Result.Fail("bad");

        Assert.False(result.Succeeded);
        Assert.Equal("bad", Assert.Single(result.Errors));
    }

    [Fact]
    public void GenericOk_ReturnsValue()
    {
        var result = Result.Ok(42);

        Assert.True(result.Succeeded);
        Assert.Equal(42, result.Value);
    }
}
