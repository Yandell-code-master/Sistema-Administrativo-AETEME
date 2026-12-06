namespace API.Dtos;

/// <summary>
/// Cuenta administrativa tal como la muestra la pantalla de Gestión de Usuarios
/// (RF-SU-01.02). El estado y la fecha de creación son detalles de persistencia:
/// la vista solo pide cuentas activas y no expone el atributo Activo.
/// </summary>
public sealed class UsuarioListadoResponse
{
    public required int IdUsuario { get; init; }
    public required string NombreCompleto { get; init; }
    public required string Correo { get; init; }
}
