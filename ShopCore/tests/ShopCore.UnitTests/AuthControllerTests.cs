using Microsoft.AspNetCore.Mvc;
using Moq;
using ShopCore.Api.Contracts.Authentication;
using ShopCore.Api.Controllers;
using ShopCore.Application.Authentication;

namespace ShopCore.UnitTests.Controllers;

public sealed class AuthControllerTests
{
    [Fact]
    public async Task Register_ForwardsAllFieldsAndReturnsCreated()
    {
        var service = new Mock<IAuthenticationService>();
        var expected = new RegisteredUserResult(Guid.NewGuid(), "Alice", "alice@shopcore.local", "Admin");
        service.Setup(item => item.RegisterAsync("Alice", "alice@shopcore.local", "Password123!", "Admin", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = new AuthController(service.Object);

        var result = await controller.Register(
            new RegisterRequest("Alice", "alice@shopcore.local", "Password123!", "Admin"),
            CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(201, objectResult.StatusCode);
        Assert.Same(expected, objectResult.Value);
        service.VerifyAll();
    }

    [Fact]
    public async Task Login_ReturnsOkWithToken()
    {
        var service = new Mock<IAuthenticationService>();
        var expected = new LoginResult("jwt-token", "Bearer", 3600);
        service.Setup(item => item.LoginAsync("alice@shopcore.local", "Password123!", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = new AuthController(service.Object);

        var result = await controller.Login(
            new LoginRequest("alice@shopcore.local", "Password123!"),
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
    }
}
