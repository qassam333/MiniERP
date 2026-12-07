using System.ComponentModel.DataAnnotations;

namespace MiniERP.Web.ViewModels;

public sealed class UserListViewModel
{
    public IReadOnlyList<UserRowViewModel> Users { get; set; } = Array.Empty<UserRowViewModel>();
}

public sealed class UserRowViewModel
{
    public string Id { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public bool IsActive { get; set; }
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
    public IReadOnlyList<string> Companies { get; set; } = Array.Empty<string>();
}

public sealed class UserEditViewModel
{
    public string? Id { get; set; }
    public bool IsNew => string.IsNullOrEmpty(Id);

    [Required, EmailAddress, StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [StringLength(200)]
    public string? DisplayName { get; set; }

    [StringLength(100, MinimumLength = 8)]
    [DataType(DataType.Password)]
    public string? Password { get; set; }

    public bool IsActive { get; set; } = true;

    public List<string> SelectedRoles { get; set; } = new();
    public List<long> SelectedCompanyIds { get; set; } = new();

    public IReadOnlyList<CheckboxOption> AvailableRoles { get; set; } = Array.Empty<CheckboxOption>();
    public IReadOnlyList<CheckboxOption> AvailableCompanies { get; set; } = Array.Empty<CheckboxOption>();
}

public sealed class CheckboxOption
{
    public string Value { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public bool IsSelected { get; set; }
}
