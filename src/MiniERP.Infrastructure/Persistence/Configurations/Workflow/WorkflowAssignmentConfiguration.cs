using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Workflow;

namespace MiniERP.Infrastructure.Persistence.Configurations.Workflow;

public sealed class WorkflowAssignmentConfiguration : IEntityTypeConfiguration<WorkflowAssignment>
{
    public void Configure(EntityTypeBuilder<WorkflowAssignment> builder)
    {
        builder.ToTable("WorkflowAssignments", "Workflow");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.DataAreaId).HasMaxLength(4).IsRequired();
        builder.Property(x => x.DocumentType).HasMaxLength(80).IsRequired();
        builder.Property(x => x.DocumentNumber).HasMaxLength(40).IsRequired();
        builder.Property(x => x.SubmittedByUserId).HasMaxLength(450).IsRequired();
        builder.Property(x => x.DecisionByUserId).HasMaxLength(450);
        builder.Property(x => x.Comments).HasMaxLength(1000);
        builder.HasIndex(x => new { x.CompanyId, x.DocumentType, x.Status });
        builder.HasOne<WorkflowDefinition>().WithMany().HasForeignKey(x => x.WorkflowDefinitionId).OnDelete(DeleteBehavior.Restrict);
    }
}
