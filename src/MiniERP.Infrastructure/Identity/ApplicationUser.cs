using Microsoft.AspNetCore.Identity;

namespace MiniERP.Infrastructure.Identity;

public sealed class ApplicationUser : IdentityUser
{
    public string? DisplayName { get; set; }
    public long? DefaultCompanyId { get; set; }
    public bool IsActive { get; set; } = true;
}
