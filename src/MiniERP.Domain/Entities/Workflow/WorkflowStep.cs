namespace MiniERP.Domain.Entities.Workflow;

using MiniERP.Domain.Common;
using MiniERP.Domain.Enums;

public sealed class WorkflowStep : Entity
{
    private WorkflowStep() { }

    public WorkflowStep(long workflowDefinitionId, int sequence, string name, string approverRole, WorkflowStepType stepType = WorkflowStepType.Approval)
    {
        WorkflowDefinitionId = workflowDefinitionId;
        Sequence = sequence;
        Name = name.Trim();
        ApproverRole = approverRole.Trim();
        StepType = stepType;
    }

    public long WorkflowDefinitionId { get; private set; }
    public int Sequence { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string ApproverRole { get; private set; } = string.Empty;
    public WorkflowStepType StepType { get; private set; }
}
