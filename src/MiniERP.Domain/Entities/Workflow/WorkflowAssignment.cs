namespace MiniERP.Domain.Entities.Workflow;

using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

public sealed class WorkflowAssignment : Entity
{
    private WorkflowAssignment() { }

    public WorkflowAssignment(long companyId, string dataAreaId, long workflowDefinitionId, string documentType, string documentNumber, long documentId, string submittedByUserId)
    {
        CompanyId = companyId;
        DataAreaId = dataAreaId;
        WorkflowDefinitionId = workflowDefinitionId;
        DocumentType = documentType.Trim();
        DocumentNumber = documentNumber.Trim();
        DocumentId = documentId;
        SubmittedByUserId = submittedByUserId;
        Status = WorkflowStatus.Pending;
        SubmittedAtUtc = DateTime.UtcNow;
    }

    public long CompanyId { get; private set; }
    public string DataAreaId { get; private set; } = string.Empty;
    public long WorkflowDefinitionId { get; private set; }
    public string DocumentType { get; private set; } = string.Empty;
    public string DocumentNumber { get; private set; } = string.Empty;
    public long DocumentId { get; private set; }
    public string SubmittedByUserId { get; private set; } = string.Empty;
    public WorkflowStatus Status { get; private set; }
    public DateTime SubmittedAtUtc { get; private set; }
    public DateTime? CompletedAtUtc { get; private set; }
    public string? DecisionByUserId { get; private set; }
    public string? Comments { get; private set; }

    public void Approve(string userId, string? comments)
    {
        if (Status != WorkflowStatus.Pending) throw new InvalidOperationException("Only pending workflow can be approved.");
        Status = WorkflowStatus.Approved;
        DecisionByUserId = userId;
        Comments = comments?.Trim();
        CompletedAtUtc = DateTime.UtcNow;
    }

    public void Reject(string userId, string? comments)
    {
        if (Status != WorkflowStatus.Pending) throw new InvalidOperationException("Only pending workflow can be rejected.");
        Status = WorkflowStatus.Rejected;
        DecisionByUserId = userId;
        Comments = comments?.Trim();
        CompletedAtUtc = DateTime.UtcNow;
    }
}
