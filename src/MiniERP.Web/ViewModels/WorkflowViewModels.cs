namespace MiniERP.Web.ViewModels;

public sealed class WorkflowDefinitionRowViewModel
{
    public long RecId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string DocumentType { get; init; } = string.Empty;
    public string? Description { get; init; }
    public bool IsActive { get; init; }
    public int StepCount { get; init; }
}

public sealed class WorkflowDefinitionEditViewModel
{
    public long? RecId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string DocumentType { get; set; } = "PurchaseOrder";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public string ApproverRole { get; set; } = "Administrator"; // simple 1-step definition for now
}

public sealed class WorkflowAssignmentRowViewModel
{
    public long RecId { get; init; }
    public string DocumentType { get; init; } = string.Empty;
    public string DocumentNumber { get; init; } = string.Empty;
    public string WorkflowName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTime SubmittedAtUtc { get; init; }
    public DateTime? CompletedAtUtc { get; init; }
    public string? DecisionByUserId { get; init; }
    public string? Comments { get; init; }
}
