using API.Models;
using System.ComponentModel.DataAnnotations;

namespace API.Dtos;

/// <summary>
/// Clase DTO que contiene los datos de una solicitud de login.
/// </summary>
public sealed class LoginRequest
{
    [Required]
    [EmailAddress]
    [MaxLength(254)]
    public string Correo { get; set; } = null!;

    [Required]
    [MaxLength(128)]
    public string Contrasena { get; set; } = null!;
}

/// <summary>
/// Clase que encapsula los datos de una respuesta de autenticacion, contiene el momento en donde se expirara y los datos del usuario.
/// </summary>
public sealed class AuthResponse
{
    public required int ExpiresIn { get; init; }
    public required UsuarioDTO UsuarioDTO { get; init; }
}

/// <summary>
/// Clase que encapsula los datos de un usuario que son necesarios para la respuesta que da la API.
/// </summary>
public sealed class UsuarioDTO
{
    public required int IdUsuario { get; init; }
    public required string Rol { get; init; }
    public required string NombreCompleto { get; init; }
    public required string Correo { get; init; }
}


