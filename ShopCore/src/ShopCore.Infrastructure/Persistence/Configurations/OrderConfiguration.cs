using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopCore.Domain.Entities;

namespace ShopCore.Infrastructure.Persistence.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(order => order.Status).HasMaxLength(20).IsRequired();
        builder.Property(order => order.Total).HasPrecision(18, 2);
        builder.Property(order => order.CreatedAt).IsRequired();
        builder.HasIndex(order => order.CustomerId).HasDatabaseName("IX_Orders_CustomerId");
        builder.HasIndex(order => order.Status).HasDatabaseName("IX_Orders_Status");
        builder.HasIndex(order => new { order.CreatedAt, order.Id }).HasDatabaseName("IX_Orders_CreatedAt_Id");
        builder.HasOne(order => order.Customer).WithMany(user => user.Orders).HasForeignKey(order => order.CustomerId).OnDelete(DeleteBehavior.NoAction);
    }
}
