using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Finance;

namespace MiniERP.Infrastructure.Persistence.Configurations.Finance;

public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntry>
{
    public void Configure(EntityTypeBuilder<LedgerEntry> builder)
    {
        builder.ToTable("LedgerEntries", "Finance");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.DebitAmount).HasPrecision(19, 4);
        builder.Property(x => x.CreditAmount).HasPrecision(19, 4);
        builder.Property(x => x.Description).HasMaxLength(500).IsRequired();
        builder.Property(x => x.SourceType).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.SourceNumber).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Reference).HasMaxLength(100);
        builder.HasIndex(x => new { x.CompanyId, x.PostingDate });
        builder.HasIndex(x => new { x.CompanyId, x.MainAccountId, x.PostingDate });
        builder.HasOne<MainAccount>().WithMany().HasForeignKey(x => x.MainAccountId).OnDelete(DeleteBehavior.Restrict);
    }
}
