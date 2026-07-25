using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopCore.Domain.Entities;

namespace ShopCore.Infrastructure.Persistence.Configurations;

internal sealed class StockReservationItemConfiguration : IEntityTypeConfiguration<StockReservationItem>
{
    public void Configure(EntityTypeBuilder<StockReservationItem> builder)
    {
        builder.ToTable("StockReservationItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.UnitPrice).HasPrecision(18, 2);
        builder.Ignore(item => item.Subtotal);
        builder.HasIndex(item => new { item.ReservationId, item.ProductId }).IsUnique()
            .HasDatabaseName("UX_StockReservationItems_Reservation_Product");
        builder.HasOne(item => item.Reservation)
            .WithMany(reservation => reservation.Items)
            .HasForeignKey(item => item.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(item => item.Product)
            .WithMany(product => product.StockReservationItems)
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
