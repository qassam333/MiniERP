using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Core;
using MiniERP.Domain.Entities.System;

namespace MiniERP.Infrastructure.Persistence.Configurations.Core;

public sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers", "Core");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.RecId).ValueGeneratedOnAdd();
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.AccountNumber).HasMaxLength(30).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.ContactName).HasMaxLength(200);
        builder.Property(x => x.Email).HasMaxLength(256);
        builder.Property(x => x.Phone).HasMaxLength(50);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3);
        builder.Property(x => x.CreditLimit).HasPrecision(18, 4);
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.ModifiedBy).HasMaxLength(450);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.CompanyId, x.AccountNumber }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.Name });
        builder.HasOne<Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
    }
}
