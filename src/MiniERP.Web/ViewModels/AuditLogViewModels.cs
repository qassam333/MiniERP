namespace MiniERP.Web.ViewModels;

public sealed class AuditLogListViewModel
{
    public IReadOnlyList<AuditLogRowViewModel> Items { get; set; } = Array.Empty<AuditLogRowViewModel>();
}

public sealed class AuditLogRowViewModel
{
    public DateTime OccurredOnUtc { get; set; }
    public string? UserName { get; set; }
    public string? DataAreaId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public string? EntityId { get; set; }
}
