using System.ComponentModel.DataAnnotations;

namespace API.Dtos;

/// <summary>
/// Clase DTO que nos permite encapsular los datos de una solicitud de registro
/// </summary>
public sealed class RegistrarAdministradorRequest
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [MaxLength(150, ErrorMessage = "El nombre completo no puede superar 150 caracteres.")]
    public string NombreCompleto { get; init; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [MaxLength(254, ErrorMessage = "El correo no puede superar 254 caracteres.")]
    public string Correo { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Contrasena { get; init; } = string.Empty;
}

/// <summary>
/// Clase DTO que contiene el correo electronico a donde se desea hacer el reenvio de verificacion
/// </summary>
public sealed class ReenviarVerificacionRequest
{
    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [MaxLength(254, ErrorMessage = "El correo no puede superar 254 caracteres.")]
    public string Correo { get; init; } = string.Empty;
}

/// <summary>
/// Clase DTO que contiene el token de verificacion del correo
/// </summary>
public sealed class VerificarCorreoRequest
{
    [Required(ErrorMessage = "El token es obligatorio.")]
    public string TokenVerificacionCorreo { get; init; } = string.Empty;
}

/// <summary>
/// Clase DTO que contiene todos los datos necesario que se pasan al navegador cuando se hace un registro
/// </summary>
public sealed class RegistroUsuarioResponse
{
    public required int IdUsuario { get; init; }
    public required string NombreCompleto { get; init; }
    public required string Correo { get; init; }
    public required bool CorreoVerificado { get; init; }
    public required string Estado { get; init; }
    public required bool CorreoEnviado { get; init; }
}
