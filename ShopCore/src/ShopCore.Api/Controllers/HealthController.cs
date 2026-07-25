using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Swashbuckle.AspNetCore.Annotations;

namespace ShopCore.Api.Controllers;

/// <summary>Expone el estado operativo de la API.</summary>
/// <param name="healthCheckService">Servicio de comprobaciones de salud.</param>
[ApiController]
[AllowAnonymous]
public sealed class HealthController(HealthCheckService healthCheckService) : ControllerBase
{
    /// <summary>Comprueba la conectividad de la API con SQL Server.</summary>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Estado Healthy o Unhealthy.</returns>
    [HttpGet("/health")]
    [SwaggerOperation(Summary = "Consultar estado de la API", Description = "Comprueba que la API puede conectarse a SQL Server.")]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<HealthResponse>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthResponse>> Get(CancellationToken cancellationToken)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);
        var response = new HealthResponse(report.Status.ToString());

        return report.Status == HealthStatus.Healthy ? Ok(response) : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}

/// <summary>Estado agregado de salud.</summary>
/// <param name="Status">Healthy o Unhealthy.</param>
public sealed record HealthResponse(string Status);
