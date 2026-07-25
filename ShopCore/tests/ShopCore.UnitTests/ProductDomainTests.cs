using ShopCore.Domain.Entities;

namespace ShopCore.UnitTests.Domain;

public sealed class ProductDomainTests
{
    [Fact]
    public void Constructor_RejectsNegativePrice()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Product("SKU-001", "Keyboard", -0.01m, 10, "Peripherals"));
    }

    [Fact]
    public void Constructor_RejectsNegativeStock()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new Product("SKU-001", "Keyboard", 10m, -1, "Peripherals"));
    }

    [Fact]
    public void DecreaseStock_RejectsInsufficientStock()
    {
        var product = new Product("SKU-001", "Keyboard", 10m, 1, "Peripherals");

        Assert.Throws<InvalidOperationException>(() => product.DecreaseStock(2));
        Assert.Equal(1, product.Stock);
    }
}
