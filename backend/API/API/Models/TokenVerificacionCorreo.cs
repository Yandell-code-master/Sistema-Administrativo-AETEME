namespace API.Models;

/// <summary>
/// Token de un solo uso para verificar el correo. Solo se guarda su hash.
/// </summary>
public sealed class TokenVerificacionCorreo
{
    public int IdTokenVerificacion { get; set; }

    public int IdUsuario { get; set; }

    public Usuario Usuario { get; set; } = null!;

    public byte[] TokenHash { get; set; } = [];

    public DateTime FechaExpiracion { get; set; }

    public DateTime? FechaUso { get; set; }
}
