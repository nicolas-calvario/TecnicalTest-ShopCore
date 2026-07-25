using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopCore.Domain.Entities;

namespace ShopCore.Infrastructure.Persistence.Configurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);
        builder.Ignore(item => item.Subtotal);
        builder.HasIndex(item => item.OrderId).HasDatabaseName("IX_OrderItems_OrderId");
        builder.HasIndex(item => item.ProductId).HasDatabaseName("IX_OrderItems_ProductId");
        builder.HasOne(item => item.Order).WithMany(order => order.Items).HasForeignKey(item => item.OrderId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Product).WithMany(product => product.OrderItems).HasForeignKey(item => item.ProductId).OnDelete(DeleteBehavior.NoAction);
    }
}
