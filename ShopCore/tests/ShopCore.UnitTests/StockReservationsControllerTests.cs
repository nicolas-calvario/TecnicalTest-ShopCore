using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ShopCore.Api.Controllers;
using ShopCore.Api.Contracts.Reservations;
using ShopCore.Application.Common;
using ShopCore.Application.Orders.Exceptions;
using ShopCore.Application.Reservations;
using System.Security.Claims;

namespace ShopCore.UnitTests.Controllers;

public sealed class StockReservationsControllerTests
{
    [Fact]
    public async Task Create_WithoutIdempotencyKey_ThrowsRequiredException()
    {
        var controller = CreateController(new Mock<IStockReservationService>().Object, Guid.NewGuid());
        var request = new CreateReservationRequest([new CreateReservationItemRequest(Guid.NewGuid(), 1)]);

        await Assert.ThrowsAsync<IdempotencyKeyRequiredException>(
            () => controller.Create(request, null, CancellationToken.None));
    }

    [Fact]
    public async Task Create_ForwardsCustomerItemsAndIdempotencyKey()
    {
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var expected = new ReservationResult(Guid.NewGuid(), "Active", 100m, DateTime.UtcNow.AddMinutes(15),
            [new ReservationItemResult(productId, 2, 50m)]);
        var service = new Mock<IStockReservationService>();
        service.Setup(item => item.CreateAsync(
                It.Is<CreateReservationCommand>(command =>
                    command.CustomerId == customerId &&
                    command.IdempotencyKey == "reserve-1" &&
                    command.Items.Single().ProductId == productId &&
                    command.Items.Single().Quantity == 2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, customerId);

        var result = await controller.Create(
            new CreateReservationRequest([new CreateReservationItemRequest(productId, 2)]),
            "reserve-1",
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ReservationResponse>(created.Value);
        Assert.Equal(expected.ReservationId, response.ReservationId);
        service.VerifyAll();
    }

    [Fact]
    public async Task GetReservations_ForwardsAuthenticatedCustomerAndCursor()
    {
        var customerId = Guid.NewGuid();
        var expected = new CursorPage<ReservationSummaryResult>([], null, false);
        var service = new Mock<IStockReservationService>();
        service.Setup(item => item.GetByCustomerAsync(
                customerId, "Active", "cursor-1", 25, It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object, customerId);

        var result = await controller.GetReservations("Active", "cursor-1", 25, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        service.VerifyAll();
    }

    private static StockReservationsController CreateController(IStockReservationService service, Guid customerId)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, customerId.ToString()),
            new Claim(ClaimTypes.Role, "Customer")
        ], "Test");
        return new StockReservationsController(service)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) }
            }
        };
    }
}
