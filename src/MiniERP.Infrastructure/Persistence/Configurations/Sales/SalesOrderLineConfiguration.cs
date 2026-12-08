using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MiniERP.Domain.Entities.Sales;

namespace MiniERP.Infrastructure.Persistence.Configurations.Sales;

public sealed class SalesOrderLineConfiguration : IEntityTypeConfiguration<SalesOrderLine>
{
    public void Configure(EntityTypeBuilder<SalesOrderLine> builder)
    {
        builder.ToTable("SalesOrderLines");
        builder.HasKey(x => x.RecId);
        builder.Property(x => x.DataAreaId).HasMaxLength(10).IsRequired();
        builder.Property(x => x.Quantity).HasPrecision(18, 4);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 4);
        builder.Property(x => x.DiscountPercent).HasPrecision(9, 4);
        builder.Property(x => x.LineAmount).HasPrecision(18, 2);
        builder.Property(x => x.ReservedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.ShippedQuantity).HasPrecision(18, 4);
        builder.Property(x => x.InvoicedQuantity).HasPrecision(18, 4);
        builder.HasIndex(x => new { x.SalesOrderId, x.LineNumber }).IsUnique();
    }
}
