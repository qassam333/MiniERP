using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Procurement;

namespace MiniERP.Infrastructure.Persistence.Configurations.Procurement;

public sealed class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> builder)
    {
        builder.ToTable("PurchaseOrderLines", "Procurement");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.RecId).ValueGeneratedOnAdd();
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(19, 4);
        builder.Property(x => x.UnitPrice).HasPrecision(19, 4);
        builder.Property(x => x.LineAmount).HasPrecision(19, 4);
        builder.Property(x => x.ReceivedQuantity).HasPrecision(19, 4);
        builder.Property(x => x.InvoicedQuantity).HasPrecision(19, 4);
        builder.Property(x => x.CreatedBy).HasMaxLength(450);
        builder.Property(x => x.ModifiedBy).HasMaxLength(450);
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => new { x.PurchaseOrderId, x.LineNumber }).IsUnique();
        builder.HasIndex(x => new { x.CompanyId, x.ProductId });

        builder.HasOne<MiniERP.Domain.Entities.System.Company>().WithMany().HasForeignKey(x => x.CompanyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<MiniERP.Domain.Entities.Core.Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}
