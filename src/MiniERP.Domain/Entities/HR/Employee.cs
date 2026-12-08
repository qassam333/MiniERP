namespace MiniERP.Domain.Entities.HR;

using MiniERP.Domain.Common;

public sealed class Employee : Entity
{
    private Employee() { }

    public Employee(long companyId, string dataAreaId, string employeeNumber, string firstName, string lastName, string? email = null)
    {
        CompanyId = companyId;
        DataAreaId = dataAreaId;
        EmployeeNumber = employeeNumber.Trim();
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email?.Trim();
        IsActive = true;
        HireDate = DateTime.UtcNow.Date;
    }

    public long CompanyId { get; private set; }
    public string DataAreaId { get; private set; } = string.Empty;
    public string EmployeeNumber { get; private set; } = string.Empty;
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? Email { get; private set; }
    public long? DepartmentId { get; private set; }
    public long? PositionId { get; private set; }
    public DateTime HireDate { get; private set; }
    public bool IsActive { get; private set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public void Update(string firstName, string lastName, string? email, long? departmentId, long? positionId, DateTime hireDate, bool isActive)
    {
        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Email = email?.Trim();
        DepartmentId = departmentId;
        PositionId = positionId;
        HireDate = hireDate.Date;
        IsActive = isActive;
    }
}
