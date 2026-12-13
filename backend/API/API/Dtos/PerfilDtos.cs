using System.ComponentModel.DataAnnotations;

namespace API.Dtos;

/// <summary>
/// Clase DTO con los datos necesarios para mostrar en la pagina Mi Perfil
/// </summary>
public sealed class PerfilDTO
{
    public required int IdUsuario { get; init; }

    public required string Rol { get; init; }

    public required string NombreCompleto { get; init; }

    public required string Correo { get; init; }

    public required bool CorreoVerificado { get; init; }

    public required DateTime FechaCreacion { get; init; }
}

/// <summary>
/// Clase DTO que tiene los datos de la solicitud de actualizacion de datos del usuario
/// </summary>
public sealed class ActualizarPerfilRequest
{
    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [MaxLength(150, ErrorMessage = "El nombre completo no puede superar 150 caracteres.")]
    public string NombreCompleto { get; init; } = string.Empty;

    [Required(ErrorMessage = "El correo es obligatorio.")]
    [EmailAddress(ErrorMessage = "El correo no tiene un formato válido.")]
    [MaxLength(254, ErrorMessage = "El correo no puede superar 254 caracteres.")]
    public string Correo { get; init; } = string.Empty;

    [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
    [MaxLength(128, ErrorMessage = "La contraseña no puede superar 128 caracteres.")]
    public string ContrasenaActual { get; init; } = string.Empty;
}

/// <summary>
/// Clase DTO que tiene los datos necesarios para hacer el cambio de la contraseña
/// </summary>
public sealed class CambiarContrasenaRequest
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
    public string ContrasenaActual { get; init; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
    public string NuevaContrasena { get; init; } = string.Empty;
}

/// <summary>
/// Clase DTO que tiene los necesario para hacer un cambio de contraseña
/// </summary>
public sealed class DarDeBajaRequest
{
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Contrasena { get; init; } = string.Empty;
}
