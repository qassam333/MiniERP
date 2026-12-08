namespace MiniERP.Web.ViewModels;

public sealed class DepartmentRowViewModel
{
    public long RecId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string? Code { get; init; }
    public bool IsActive { get; init; }
}

public sealed class DepartmentEditViewModel
{
    public long? RecId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PositionRowViewModel
{
    public long RecId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Department { get; init; } = "-";
    public bool IsActive { get; init; }
}

public sealed class PositionEditViewModel
{
    public long? RecId { get; set; }
    public string Title { get; set; } = string.Empty;
    public long? DepartmentId { get; set; }
    public bool IsActive { get; set; } = true;
    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Departments { get; set; } = [];
}

public sealed class EmployeeRowViewModel
{
    public long RecId { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string? Email { get; init; }
    public string Department { get; init; } = "-";
    public string Position { get; init; } = "-";
    public bool IsActive { get; init; }
}

public sealed class EmployeeEditViewModel
{
    public long? RecId { get; set; }
    public string EmployeeNumber { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public long? DepartmentId { get; set; }
    public long? PositionId { get; set; }
    public DateTime HireDate { get; set; } = DateTime.UtcNow.Date;
    public bool IsActive { get; set; } = true;
    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Departments { get; set; } = [];
    public IReadOnlyList<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> Positions { get; set; } = [];
}
