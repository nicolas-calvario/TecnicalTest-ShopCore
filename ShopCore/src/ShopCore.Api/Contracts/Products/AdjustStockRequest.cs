using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Products;

/// <summary>Nuevo valor absoluto del inventario.</summary>
/// <param name="Stock">Stock no negativo.</param>
public sealed record AdjustStockRequest([Required, Range(0, int.MaxValue)] int? Stock);
