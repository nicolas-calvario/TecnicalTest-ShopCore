using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopCore.Api.Contracts.Products;
using ShopCore.Application.Common;
using ShopCore.Application.Products;
using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Controllers;

/// <summary>Expone el catálogo y las operaciones administrativas de productos.</summary>
/// <param name="productService">Servicio de productos.</param>
[ApiController]
[Route("api/products")]
[SwaggerTag("Consulta del catálogo y administración de productos e inventario.")]
public sealed class ProductsController(IProductService productService) : ControllerBase
{
    /// <summary>Consulta el catálogo paginado.</summary>
    /// <param name="category">Categoría opcional.</param>
    /// <param name="page">Número de página.</param>
    /// <param name="pageSize">Elementos por página.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Productos y metadatos de paginación.</returns>
    [HttpGet]
    [AllowAnonymous]
    [SwaggerOperation(Summary = "Consultar catálogo", Description = "Devuelve el catálogo público paginado. Permite filtrar por categoría y admite un máximo de 100 productos por página.")]
    [ProducesResponseType<PagedResult<ProductCatalogItem>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ProductCatalogItem>>> GetCatalog([FromQuery] string? category = null, [FromQuery, Range(1, int.MaxValue)] int page = 1, [FromQuery, Range(1, 100)] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        return Ok(await productService.GetCatalogAsync(category, page, pageSize, cancellationToken));
    }

    /// <summary>Consulta un producto y su ETag.</summary>
    /// <param name="id">Identificador del producto.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Detalle actual del producto.</returns>
    [HttpGet("{id:guid}")]
    [Authorize]
    [SwaggerOperation(Summary = "Consultar producto por ID", Description = "Devuelve un producto y su ETag actual tanto en el header ETag como en el cuerpo. Requiere un JWT válido.")]
    [ProducesResponseType<ProductResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductResult>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await productService.GetAsync(id, cancellationToken);
        Response.Headers.ETag = result.Etag;
        return Ok(result);
    }

    /// <summary>Crea un producto.</summary>
    /// <param name="request">Datos del producto.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Producto creado y ETag inicial.</returns>
    [HttpPost]
    [Authorize(Policy = "Admin")]
    [SwaggerOperation(Summary = "Crear producto", Description = "Crea un producto y devuelve su ubicación y ETag inicial. Requiere el rol Admin y un SKU único.")]
    [ProducesResponseType<CreatedProductResult>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CreatedProductResult>> Create(CreateProductRequest request, CancellationToken cancellationToken)
    {
        var result = await productService.CreateAsync(request.Sku, request.Name, request.Price!.Value, request.Stock!.Value, request.Category, cancellationToken);
        Response.Headers.ETag = result.Etag;
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Actualiza precio y stock con concurrencia optimista.</summary>
    /// <param name="id">Identificador del producto.</param>
    /// <param name="request">Nuevos valores.</param>
    /// <param name="ifMatch">ETag vigente.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Producto actualizado y nuevo ETag.</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = "Admin")]
    [SwaggerOperation(Summary = "Actualizar producto", Description = "Actualiza precio y stock mediante concurrencia optimista. Requiere el rol Admin y el ETag vigente en el header If-Match.")]
    [ProducesResponseType<ProductResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status428PreconditionRequired)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ProductResult>> Update(Guid id, UpdateProductRequest request, [FromHeader(Name = "If-Match")] string? ifMatch, CancellationToken cancellationToken)
    {
        var result = await productService.UpdateAsync(id, request.Price!.Value, request.Stock!.Value, ifMatch, cancellationToken);
        Response.Headers.ETag = result.Etag;
        return Ok(result);
    }

    /// <summary>Elimina un producto sin referencias.</summary>
    /// <param name="id">Identificador del producto.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "Admin")]
    [SwaggerOperation(Summary = "Eliminar producto", Description = "Elimina un producto que no esté referenciado por órdenes. Requiere el rol Admin.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await productService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Establece el stock absoluto de un producto.</summary>
    /// <param name="id">Identificador del producto.</param>
    /// <param name="request">Nuevo stock.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Stock actualizado.</returns>
    [HttpPatch("{id:guid}/stock")]
    [Authorize(Policy = "Admin")]
    [SwaggerOperation(Summary = "Ajustar stock", Description = "Establece el stock absoluto del producto. El valor debe ser mayor o igual a cero y requiere el rol Admin.")]
    [ProducesResponseType<StockResult>(StatusCodes.Status200OK)]
    public async Task<ActionResult<StockResult>> AdjustStock(Guid id, AdjustStockRequest request, CancellationToken cancellationToken)
    {
        return Ok(await productService.AdjustStockAsync(id, request.Stock!.Value, cancellationToken));
    }
}
