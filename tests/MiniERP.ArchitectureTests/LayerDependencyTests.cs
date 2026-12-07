using NetArchTest.Rules;

namespace MiniERP.ArchitectureTests;

public class LayerDependencyTests
{
    private const string Domain = "MiniERP.Domain";
    private const string Application = "MiniERP.Application";
    private const string Infrastructure = "MiniERP.Infrastructure";
    private const string Web = "MiniERP.Web";
    private const string Contracts = "MiniERP.Contracts";

    [Fact]
    public void Domain_ShouldNotDependOnOtherLayers()
    {
        var result = Types.InAssembly(typeof(MiniERP.Domain.Common.Entity).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(Application, Infrastructure, Web, Contracts)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrWeb()
    {
        var result = Types.InAssembly(typeof(MiniERP.Application.Common.Models.Result).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(Infrastructure, Web)
            .GetResult();

        Assert.True(result.IsSuccessful, FormatFailures(result));
    }

    private static string FormatFailures(TestResult result)
        => result.IsSuccessful ? string.Empty : string.Join(Environment.NewLine, result.FailingTypeNames ?? []);
}
