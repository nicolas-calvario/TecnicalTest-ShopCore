using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Products;

/// <summary>Datos para crear un producto.</summary>
/// <param name="Sku">Identificador comercial único.</param>
/// <param name="Name">Nombre del producto.</param>
/// <param name="Price">Precio no negativo.</param>
/// <param name="Stock">Existencias iniciales no negativas.</param>
/// <param name="Category">Categoría del catálogo.</param>
public sealed record CreateProductRequest(
    [Required, MaxLength(50)] string Sku,
    [Required, MaxLength(200)] string Name,
    [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")] decimal? Price,
    [Required, Range(0, int.MaxValue)] int? Stock,
    [Required, MaxLength(100)] string Category);
