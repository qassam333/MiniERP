using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Workflow;

namespace MiniERP.Infrastructure.Persistence.Configurations.Workflow;

public sealed class WorkflowStepConfiguration : IEntityTypeConfiguration<WorkflowStep>
{
    public void Configure(EntityTypeBuilder<WorkflowStep> builder)
    {
        builder.ToTable("WorkflowSteps", "Workflow");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.Name).HasMaxLength(150).IsRequired();
        builder.Property(x => x.ApproverRole).HasMaxLength(100).IsRequired();
        builder.HasIndex(x => new { x.WorkflowDefinitionId, x.Sequence }).IsUnique();
        builder.HasOne<WorkflowDefinition>().WithMany().HasForeignKey(x => x.WorkflowDefinitionId).OnDelete(DeleteBehavior.Cascade);
    }
}
