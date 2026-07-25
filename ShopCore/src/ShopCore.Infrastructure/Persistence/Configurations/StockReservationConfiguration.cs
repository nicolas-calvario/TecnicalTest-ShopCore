using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopCore.Domain.Entities;

namespace ShopCore.Infrastructure.Persistence.Configurations;

internal sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> builder)
    {
        builder.ToTable("StockReservations");
        builder.HasKey(reservation => reservation.Id);
        builder.Property(reservation => reservation.Status).HasMaxLength(20).IsRequired();
        builder.Property(reservation => reservation.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(reservation => reservation.RequestHash).HasMaxLength(64).IsRequired();
        builder.Property(reservation => reservation.Total).HasPrecision(18, 2);
        builder.Property(reservation => reservation.RowVersion).IsRowVersion();
        builder.HasIndex(reservation => new { reservation.Status, reservation.ExpiresAt })
            .HasDatabaseName("IX_StockReservations_Status_ExpiresAt");
        builder.HasIndex(reservation => reservation.CustomerId)
            .HasDatabaseName("IX_StockReservations_CustomerId");
        builder.HasIndex(reservation => new { reservation.CustomerId, reservation.IdempotencyKey }).IsUnique()
            .HasDatabaseName("UX_StockReservations_Customer_Key");
        builder.HasOne(reservation => reservation.Customer)
            .WithMany(user => user.StockReservations)
            .HasForeignKey(reservation => reservation.CustomerId)
            .OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(reservation => reservation.ConfirmedOrder)
            .WithOne(order => order.StockReservation)
            .HasForeignKey<StockReservation>(reservation => reservation.ConfirmedOrderId)
            .OnDelete(DeleteBehavior.NoAction);
    }
}
