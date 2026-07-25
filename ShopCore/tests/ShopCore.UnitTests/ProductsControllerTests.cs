using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ShopCore.Api.Contracts.Products;
using ShopCore.Api.Controllers;
using ShopCore.Application.Products;

namespace ShopCore.UnitTests.Controllers;

public sealed class ProductsControllerTests
{
    [Fact]
    public async Task GetById_ReturnsProductAndSetsEtagHeader()
    {
        var productId = Guid.NewGuid();
        var expected = Product(productId, "\"etag-1\"");
        var service = new Mock<IProductService>();
        service.Setup(item => item.GetAsync(productId, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = CreateController(service.Object);

        var result = await controller.GetById(productId, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        Assert.Equal(expected.Etag, controller.Response.Headers.ETag);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAndSetsEtagHeader()
    {
        var expected = new CreatedProductResult(Guid.NewGuid(), "SKU-001", 10, "\"etag-1\"");
        var service = new Mock<IProductService>();
        service.Setup(item => item.CreateAsync("SKU-001", "Keyboard", 499m, 10, "Peripherals", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object);

        var result = await controller.Create(
            new CreateProductRequest("SKU-001", "Keyboard", 499m, 10, "Peripherals"),
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        Assert.Equal(nameof(ProductsController.GetById), created.ActionName);
        Assert.Equal(expected.Id, created.RouteValues!["id"]);
        Assert.Equal(expected.Etag, controller.Response.Headers.ETag);
    }

    [Fact]
    public async Task Update_ForwardsIfMatchAndSetsNewEtag()
    {
        var productId = Guid.NewGuid();
        var expected = Product(productId, "\"etag-2\"");
        var service = new Mock<IProductService>();
        service.Setup(item => item.UpdateAsync(productId, 549m, 4, "\"etag-1\"", It.IsAny<CancellationToken>()))
            .ReturnsAsync(expected);
        var controller = CreateController(service.Object);

        var result = await controller.Update(
            productId,
            new UpdateProductRequest(549m, 4),
            "\"etag-1\"",
            CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
        Assert.Equal(expected.Etag, controller.Response.Headers.ETag);
        service.VerifyAll();
    }

    [Fact]
    public async Task AdjustStock_ReturnsServiceResult()
    {
        var productId = Guid.NewGuid();
        var expected = new StockResult(productId, 20);
        var service = new Mock<IProductService>();
        service.Setup(item => item.AdjustStockAsync(productId, 20, It.IsAny<CancellationToken>())).ReturnsAsync(expected);
        var controller = CreateController(service.Object);

        var result = await controller.AdjustStock(productId, new AdjustStockRequest(20), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        Assert.Same(expected, ok.Value);
    }

    private static ProductsController CreateController(IProductService service)
    {
        return new ProductsController(service)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    private static ProductResult Product(Guid id, string etag)
        => new(id, "SKU-001", "Keyboard", 499m, 10, "Peripherals", etag);
}
