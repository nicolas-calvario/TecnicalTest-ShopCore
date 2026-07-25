using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopCore.Domain.Entities;

namespace ShopCore.Infrastructure.Persistence.Configurations;

internal sealed class IdempotencyRequestConfiguration : IEntityTypeConfiguration<IdempotencyRequest>
{
    public void Configure(EntityTypeBuilder<IdempotencyRequest> builder)
    {
        builder.ToTable("IdempotencyRequests");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(request => request.IdempotencyKey).HasMaxLength(100).IsRequired();
        builder.Property(request => request.RequestHash).HasMaxLength(128).IsRequired();
        builder.Property(request => request.ResponseBody).HasColumnType("nvarchar(max)");
        builder.Property(request => request.Status).HasMaxLength(20).IsRequired();
        builder.HasIndex(request => new { request.UserId, request.IdempotencyKey }).IsUnique().HasDatabaseName("UX_IdempotencyRequests_User_Key");
        builder.HasIndex(request => request.OrderId).HasDatabaseName("IX_IdempotencyRequests_OrderId").HasFilter("[OrderId] IS NOT NULL");
        builder.HasOne(request => request.User).WithMany(user => user.IdempotencyRequests).HasForeignKey(request => request.UserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne(request => request.Order).WithOne(order => order.IdempotencyRequest).HasForeignKey<IdempotencyRequest>(request => request.OrderId).OnDelete(DeleteBehavior.NoAction);
    }
}
