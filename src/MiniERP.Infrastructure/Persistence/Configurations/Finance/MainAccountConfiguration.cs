using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Finance;

namespace MiniERP.Infrastructure.Persistence.Configurations.Finance;

public sealed class MainAccountConfiguration : IEntityTypeConfiguration<MainAccount>
{
    public void Configure(EntityTypeBuilder<MainAccount> builder)
    {
        builder.ToTable("MainAccounts", "Finance");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.AccountNumber).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.AccountType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.CompanyId, x.AccountNumber }).IsUnique();
    }
}
