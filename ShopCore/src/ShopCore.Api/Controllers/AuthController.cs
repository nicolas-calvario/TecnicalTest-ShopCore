using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ShopCore.Api.Contracts.Authentication;
using ShopCore.Application.Authentication;
using Swashbuckle.AspNetCore.Annotations;

namespace ShopCore.Api.Controllers;

/// <summary>Expone las operaciones públicas de autenticación.</summary>
/// <param name="authenticationService">Servicio de autenticación.</param>
[ApiController]
[Route("api/auth")]
[AllowAnonymous]
[SwaggerTag("Registro de clientes y emisión de tokens JWT.")]
public sealed class AuthController(IAuthenticationService authenticationService) : ControllerBase
{
    /// <summary>Registra un usuario.</summary>
    /// <param name="request">Datos del nuevo usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Usuario registrado sin información sensible.</returns>
    [HttpPost("register")]
    [SwaggerOperation(Summary = "Registrar usuario", Description = "Crea un usuario con email, password y rol. El rol es obligatorio y únicamente admite los valores exactos Admin o Customer.")]
    [ProducesResponseType<RegisteredUserResult>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        var result = await authenticationService.RegisterAsync(request.Name, request.Email, request.Password, request.Role, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    /// <summary>Obtiene un token JWT Bearer.</summary>
    /// <param name="request">Credenciales del usuario.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Token de acceso y tiempo de expiración.</returns>
    [HttpPost("login")]
    [SwaggerOperation(Summary = "Iniciar sesión", Description = "Valida las credenciales del usuario y devuelve un token JWT Bearer con su identificador, correo, rol y tiempo de expiración.")]
    [ProducesResponseType<LoginResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<LoginResult>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        return Ok(await authenticationService.LoginAsync(request.Email, request.Password, cancellationToken));
    }
}
