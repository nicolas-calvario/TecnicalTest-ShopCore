using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ShopCore.Api.Contracts.Orders;
using ShopCore.Api.Controllers;
using ShopCore.Application.Common;
using ShopCore.Application.Orders;
using ShopCore.Application.Orders.Exceptions;
using System.Security.Claims;

namespace ShopCore.UnitTests.Controllers;

public sealed class OrdersControllerTests
{
    [Fact]
    public async Task Create_WithoutIdempotencyKey_ThrowsRequiredException()
    {
        var controller = CreateController(new Mock<IOrderService>().Object, Guid.NewGuid(), "Customer");
        var request = new CreateOrderRequest([new CreateOrderItemRequest(Guid.NewGuid(), 1)]);

        await Assert.ThrowsAsync<IdempotencyKeyRequiredException>(
            () => controller.Create(request, null, CancellationToken.None));
    }

    [Fact]
    public async Task Create_BuildsCommandForAuthenticatedCustomerAndReturnsCreated()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var service = new Mock<IOrderService>();
        service.Setup(item => item.CreateAsync(
                It.Is<CreateOrderCommand>(command =>
                    command.CustomerId == customerId &&
                    command.IdempotencyKey == "key-1" &&
                    command.Items.Single().ProductId == productId &&
                    command.Items.Single().Quantity == 2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new OrderResult(orderId, "Confirmed", 100m, [new OrderItemResult(productId, 2, 50m)], false));
        var controller = CreateController(service.Object, customerId, "Customer");

        var result = await controller.Create(
            new CreateOrderRequest([new CreateOrderItemRequest(productId, 2)]),
            "key-1",
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<OrderResponse>(created.Value);
        Assert.Equal(orderId, response.OrderId);
        Assert.Equal(100m, response.Total);
        service.VerifyAll();
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Customer", false)]
    public async Task GetById_ForwardsRequesterAndAdminStatus(string role, bool expectedIsAdmin)
    {
        var requesterId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        var expected = new OrderDetailsResult(orderId, "Confirmed", 10m, []);
        var service = new Mock<IOrderService>();
        service.Setup(item => item.GetByIdAsync(orderId, requesterId, expectedIsAdmin, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, requesterId, role);

        var result = await controller.GetById(orderId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<OrderResponse>(ok.Value);
        Assert.Equal(orderId, response.OrderId);
        service.VerifyAll();
    }

    [Fact]
    public async Task GetOrders_ForwardsCursorLimitAndRequestedFilter()
    {
        var requesterId = Guid.NewGuid();
        var expected = new CursorPage<OrderSummaryResult>([], null, false);
        var service = new Mock<IOrderService>();
        service.Setup(item => item.GetOrdersAsync(requesterId, false, "Confirmed", "cursor-1", 25, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, requesterId, "Customer");

        var result = await controller.GetOrders("Confirmed", "cursor-1", 25, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        service.VerifyAll();
    }

    private static OrdersController CreateController(IOrderService service, Guid userId, string role)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Role, role)
        ], "Test");
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        return new OrdersController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }
}
