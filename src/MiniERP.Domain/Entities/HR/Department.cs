namespace MiniERP.Domain.Entities.HR;

using MiniERP.Domain.Common;

public sealed class Department : Entity
{
    private Department() { }

    public Department(long companyId, string dataAreaId, string name, string? code = null)
    {
        CompanyId = companyId;
        DataAreaId = dataAreaId;
        Name = name.Trim();
        Code = code?.Trim();
        IsActive = true;
    }

    public long CompanyId { get; private set; }
    public string DataAreaId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Code { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string? code, bool isActive)
    {
        Name = name.Trim();
        Code = code?.Trim();
        IsActive = isActive;
    }
}
