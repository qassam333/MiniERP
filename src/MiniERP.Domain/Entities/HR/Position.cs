namespace MiniERP.Domain.Entities.HR;

using MiniERP.Domain.Common;

public sealed class Position : Entity
{
    private Position() { }

    public Position(long companyId, string dataAreaId, string title, long? departmentId = null)
    {
        CompanyId = companyId;
        DataAreaId = dataAreaId;
        Title = title.Trim();
        DepartmentId = departmentId;
        IsActive = true;
    }

    public long CompanyId { get; private set; }
    public string DataAreaId { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public long? DepartmentId { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string title, long? departmentId, bool isActive)
    {
        Title = title.Trim();
        DepartmentId = departmentId;
        IsActive = isActive;
    }
}
