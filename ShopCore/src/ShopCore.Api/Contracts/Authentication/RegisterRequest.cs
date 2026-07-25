using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Authentication;

/// <summary>Datos necesarios para registrar un usuario.</summary>
/// <param name="Email">Correo electrónico único.</param>
/// <param name="Password">Contraseña de al menos ocho caracteres.</param>
public sealed record RegisterRequest(
    [Required, MaxLength(200)] string Name,
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(8)] string Password,
    [Required, RegularExpression("^(Admin|Customer)$", ErrorMessage = "Role must be Admin or Customer.")] string Role);
