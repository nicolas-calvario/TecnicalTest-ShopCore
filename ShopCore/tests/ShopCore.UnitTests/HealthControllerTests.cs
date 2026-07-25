using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using ShopCore.Api.Controllers;

namespace ShopCore.UnitTests.Controllers;

public sealed class HealthControllerTests
{
    [Fact]
    public async Task Get_WhenChecksAreHealthy_ReturnsOk()
    {
        using var provider = BuildHealthServices(HealthCheckResult.Healthy());
        var controller = new HealthController(provider.GetRequiredService<HealthCheckService>());

        var result = await controller.Get(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<HealthResponse>(ok.Value);
        Assert.Equal("Healthy", response.Status);
    }

    [Fact]
    public async Task Get_WhenCheckIsUnhealthy_ReturnsServiceUnavailable()
    {
        using var provider = BuildHealthServices(HealthCheckResult.Unhealthy());
        var controller = new HealthController(provider.GetRequiredService<HealthCheckService>());

        var result = await controller.Get(CancellationToken.None);

        var unavailable = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(503, unavailable.StatusCode);
        var response = Assert.IsType<HealthResponse>(unavailable.Value);
        Assert.Equal("Unhealthy", response.Status);
    }

    private static ServiceProvider BuildHealthServices(HealthCheckResult result)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddHealthChecks().AddCheck("database", () => result);
        return services.BuildServiceProvider();
    }
}
