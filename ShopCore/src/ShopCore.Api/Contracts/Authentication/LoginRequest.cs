using System.ComponentModel.DataAnnotations;

namespace ShopCore.Api.Contracts.Authentication;

/// <summary>Credenciales utilizadas para obtener un token JWT.</summary>
/// <param name="Email">Correo electrónico registrado.</param>
/// <param name="Password">Contraseña del usuario.</param>
public sealed record LoginRequest([Required, EmailAddress, MaxLength(256)] string Email, [Required] string Password);
