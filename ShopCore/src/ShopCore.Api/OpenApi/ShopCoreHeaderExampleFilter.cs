using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using System.Text.Json.Nodes;

namespace ShopCore.Api.OpenApi;

internal sealed class ShopCoreHeaderExampleFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            parameter.Example = parameter.Name switch
            {
                "If-Match" => JsonValue.Create("\"AAAAAAAAB9E=\""),
                "Idempotency-Key" => JsonValue.Create("8f3c1d2e-4b73-9404-b6e2-a3456876"),
                _ => parameter.Example
            };
        }
    }
}
