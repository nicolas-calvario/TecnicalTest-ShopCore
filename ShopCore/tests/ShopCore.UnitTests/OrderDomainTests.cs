using ShopCore.Domain.Entities;

namespace ShopCore.UnitTests.Domain;

public sealed class OrderDomainTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void OrderItem_RejectsNonPositiveQuantity(int quantity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new OrderItem(Guid.NewGuid(), quantity, 10m));
    }

    [Fact]
    public void Constructor_RejectsOrderWithoutItems()
    {
        Assert.Throws<ArgumentException>(
            () => new Order(Guid.NewGuid(), []));
    }

    [Fact]
    public void Constructor_CalculatesTotalFromItemSubtotals()
    {
        OrderItem[] items =
        [
            new(Guid.NewGuid(), 2, 549m),
            new(Guid.NewGuid(), 1, 299m)
        ];

        var order = new Order(Guid.NewGuid(), items);

        Assert.Equal(1397m, order.Total);
    }
}
