using System.ComponentModel.DataAnnotations;

namespace MiniERP.Web.ViewModels;

public sealed class RoleListViewModel
{
    public IReadOnlyList<RoleRowViewModel> Roles { get; set; } = Array.Empty<RoleRowViewModel>();
}

public sealed class RoleRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int UserCount { get; set; }
    public int PermissionCount { get; set; }
    public bool IsSystemRole { get; set; }
}

public sealed class RoleEditViewModel
{
    public string? Id { get; set; }
    public bool IsNew => string.IsNullOrEmpty(Id);
    public bool IsSystemRole { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    public List<string> SelectedPermissions { get; set; } = new();
    public IReadOnlyList<CheckboxOption> AvailablePermissions { get; set; } = Array.Empty<CheckboxOption>();
}
