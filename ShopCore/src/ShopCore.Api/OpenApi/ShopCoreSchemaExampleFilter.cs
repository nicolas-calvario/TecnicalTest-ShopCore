using Microsoft.OpenApi;
using ShopCore.Api.Contracts.Authentication;
using ShopCore.Api.Contracts.Orders;
using ShopCore.Api.Contracts.Products;
using ShopCore.Api.Contracts.Reservations;
using ShopCore.Api.Controllers;
using ShopCore.Application.Authentication;
using ShopCore.Application.Orders;
using ShopCore.Application.Products;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;

namespace ShopCore.Api.OpenApi;

internal sealed class ShopCoreSchemaExampleFilter : ISchemaFilter
{
    private static readonly IReadOnlyDictionary<Type, string> Examples = new Dictionary<Type, string>
    {
        [typeof(RegisterRequest)] = """{"name":"Customer","email":"customer@shopcore.local","password":"Customer123!","role":"Customer"}""",
        [typeof(LoginRequest)] = """{"email":"customer@shopcore.local","password":"Customer123!"}""",
        [typeof(CreateProductRequest)] = """{"sku":"SKU-001","name":"Teclado","price":499.00,"stock":50,"category":"Periféricos"}""",
        [typeof(UpdateProductRequest)] = """{"price":549.00,"stock":45}""",
        [typeof(AdjustStockRequest)] = """{"stock":60}""",
        [typeof(CreateOrderRequest)] = """{"items":[{"productId":"11111111-1111-1111-1111-111111111111","quantity":2}]}""",
        [typeof(CreateReservationRequest)] = """{"items":[{"productId":"11111111-1111-1111-1111-111111111111","quantity":2}]}""",
        [typeof(RegisteredUserResult)] = """{"id":"22222222-2222-2222-2222-222222222222","name":"Customer","email":"customer@shopcore.local","role":"Customer"}""",
        [typeof(LoginResult)] = """{"accessToken":"eyJhbGciOiJIUzI1NiIs...","tokenType":"Bearer","expiresIn":3600}""",
        [typeof(ProductResult)] = """{"id":"11111111-1111-1111-1111-111111111111","sku":"SKU-001","name":"Teclado","price":549.00,"stock":45,"category":"Periféricos","etag":"\"AAAAAAAAB9F=\""}""",
        [typeof(CreatedProductResult)] = """{"id":"11111111-1111-1111-1111-111111111111","sku":"SKU-001","stock":50,"etag":"\"AAAAAAAAB9E=\""}""",
        [typeof(StockResult)] = """{"id":"11111111-1111-1111-1111-111111111111","stock":60}""",
        [typeof(OrderResponse)] = """{"orderId":"33333333-3333-3333-3333-333333333333","status":"Confirmed","total":1098.00,"items":[{"productId":"11111111-1111-1111-1111-111111111111","quantity":2,"unitPrice":549.00}]}""",
        [typeof(OrderSummaryResult)] = """{"orderId":"33333333-3333-3333-3333-333333333333","status":"Confirmed","total":1098.00}""",
        [typeof(ReservationResponse)] = """{"reservationId":"44444444-4444-4444-4444-444444444444","status":"Active","total":1098.00,"expiresAt":"2026-07-25T18:45:00Z","items":[{"productId":"11111111-1111-1111-1111-111111111111","quantity":2,"unitPrice":549.00}]}""",
        [typeof(HealthResponse)] = """{"status":"Healthy"}""",
        [typeof(Microsoft.AspNetCore.Mvc.ProblemDetails)] = """{"type":"https://httpstatuses.io/409","title":"Insufficient stock","status":409,"productId":"11111111-1111-1111-1111-111111111111","available":1}"""
    };

    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is OpenApiSchema mutableSchema && Examples.TryGetValue(context.Type, out var example))
            mutableSchema.Example = JsonNode.Parse(example);
    }
}
