namespace MiniERP.Web.ViewModels;

public sealed class DashboardViewModel
{
    public string CompanyName { get; init; } = "No company selected";
    public string? DataAreaId { get; init; }
    public string EnvironmentName { get; init; } = "Development";
    public IReadOnlyList<DashboardModuleCard> Modules { get; init; } = Array.Empty<DashboardModuleCard>();
}

public sealed class DashboardModuleCard
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string Status { get; init; } = "Planned";
    public string Icon { get; init; } = "bi-box";
}
