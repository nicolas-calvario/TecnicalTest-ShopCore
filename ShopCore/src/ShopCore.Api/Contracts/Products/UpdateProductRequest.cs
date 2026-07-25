using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Products;

/// <summary>Valores mutables de un producto.</summary>
/// <param name="Price">Nuevo precio no negativo.</param>
/// <param name="Stock">Nuevo stock no negativo.</param>
public sealed record UpdateProductRequest(
    [Required, Range(typeof(decimal), "0", "79228162514264337593543950335")] decimal? Price,
    [Required, Range(0, int.MaxValue)] int? Stock);
