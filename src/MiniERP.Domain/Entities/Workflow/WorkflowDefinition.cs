namespace MiniERP.Domain.Entities.Workflow;

using MiniERP.Domain.Common;

public sealed class WorkflowDefinition : Entity
{
    private WorkflowDefinition() { }

    public WorkflowDefinition(long companyId, string dataAreaId, string name, string documentType, string? description = null)
    {
        CompanyId = companyId;
        DataAreaId = dataAreaId;
        Name = name.Trim();
        DocumentType = documentType.Trim();
        Description = description?.Trim();
        IsActive = true;
    }

    public long CompanyId { get; private set; }
    public string DataAreaId { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string DocumentType { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }

    public void Update(string name, string documentType, string? description, bool isActive)
    {
        Name = name.Trim();
        DocumentType = documentType.Trim();
        Description = description?.Trim();
        IsActive = isActive;
    }
}
