using System.ComponentModel.DataAnnotations;

namespace API.Dtos;

/// <summary>
/// Objeto DTO con los datos necesarios para mostrar en la pagina Mi Perfil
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

public sealed class CambiarContrasenaRequest
{
    [Required(ErrorMessage = "La contraseña actual es obligatoria.")]
    public string ContrasenaActual { get; init; } = string.Empty;

    [Required(ErrorMessage = "La nueva contraseña es obligatoria.")]
    public string NuevaContrasena { get; init; } = string.Empty;
}

public sealed class DarDeBajaRequest
{
    [Required(ErrorMessage = "La contraseña es obligatoria.")]
    public string Contrasena { get; init; } = string.Empty;
}
