using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Finance;

namespace MiniERP.Infrastructure.Persistence.Configurations.Finance;

public sealed class GeneralJournalLineConfiguration : IEntityTypeConfiguration<GeneralJournalLine>
{
    public void Configure(EntityTypeBuilder<GeneralJournalLine> builder)
    {
        builder.ToTable("GeneralJournalLines", "Finance");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.DebitAmount).HasPrecision(19, 4);
        builder.Property(x => x.CreditAmount).HasPrecision(19, 4);
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.HasIndex(x => new { x.GeneralJournalId, x.LineNumber }).IsUnique();
        builder.HasOne<MainAccount>().WithMany().HasForeignKey(x => x.MainAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
