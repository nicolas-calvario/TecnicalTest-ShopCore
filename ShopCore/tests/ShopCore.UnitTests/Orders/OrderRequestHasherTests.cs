using ShopCore.Application.Orders;
using ShopCore.Infrastructure.Orders;

namespace ShopCore.UnitTests.Orders;

public sealed class OrderRequestHasherTests
{
    private static readonly Guid FirstProductId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SecondProductId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void Compute_ReturnsSameHash_WhenItemsHaveDifferentOrder()
    {
        CreateOrderItemCommand[] first =
        [
            new(FirstProductId, 2),
            new(SecondProductId, 1)
        ];
        CreateOrderItemCommand[] second =
        [
            new(SecondProductId, 1),
            new(FirstProductId, 2)
        ];

        Assert.Equal(OrderRequestHasher.Compute(first), OrderRequestHasher.Compute(second));
    }

    [Fact]
    public void Compute_ReturnsDifferentHash_WhenQuantityChanges()
    {
        CreateOrderItemCommand[] original = [new(FirstProductId, 1)];
        CreateOrderItemCommand[] changed = [new(FirstProductId, 2)];

        Assert.NotEqual(OrderRequestHasher.Compute(original), OrderRequestHasher.Compute(changed));
    }

    [Fact]
    public void Compute_ReturnsDifferentHash_WhenProductChanges()
    {
        CreateOrderItemCommand[] first = [new(FirstProductId, 1)];
        CreateOrderItemCommand[] second = [new(SecondProductId, 1)];

        Assert.NotEqual(OrderRequestHasher.Compute(first), OrderRequestHasher.Compute(second));
    }

    [Fact]
    public void Compute_ReturnsUppercaseSha256Hex()
    {
        CreateOrderItemCommand[] items = [new(FirstProductId, 1)];

        var hash = OrderRequestHasher.Compute(items);

        Assert.Matches("^[0-9A-F]{64}$", hash);
    }
}
