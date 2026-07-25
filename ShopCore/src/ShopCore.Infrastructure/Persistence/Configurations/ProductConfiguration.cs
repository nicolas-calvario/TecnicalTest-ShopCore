using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShopCore.Domain.Entities;

namespace ShopCore.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Products");
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).HasDefaultValueSql("NEWSEQUENTIALID()");
        builder.Property(product => product.Sku).HasMaxLength(50).IsRequired();
        builder.Property(product => product.Name).HasMaxLength(200).IsRequired();
        builder.Property(product => product.Price).HasPrecision(18, 2);
        builder.Property(product => product.Category).HasMaxLength(100).IsRequired();
        builder.Property(product => product.RowVersion).IsRowVersion().IsConcurrencyToken();
        builder.HasIndex(product => product.Sku).IsUnique().HasDatabaseName("UX_Products_Sku");
        builder.HasIndex(product => product.Category).HasDatabaseName("IX_Products_Category");
    }
}
