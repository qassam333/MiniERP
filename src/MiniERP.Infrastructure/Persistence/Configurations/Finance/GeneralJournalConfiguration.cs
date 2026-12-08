using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Finance;

namespace MiniERP.Infrastructure.Persistence.Configurations.Finance;

public sealed class GeneralJournalConfiguration : IEntityTypeConfiguration<GeneralJournal>
{
    public void Configure(EntityTypeBuilder<GeneralJournal> builder)
    {
        builder.ToTable("GeneralJournals", "Finance");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.JournalNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.PostedBy).HasMaxLength(256);
        builder.HasIndex(x => new { x.CompanyId, x.JournalNumber }).IsUnique();
        builder.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.GeneralJournalId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
