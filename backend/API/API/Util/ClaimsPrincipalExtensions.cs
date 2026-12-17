using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace API.Util;

/// <summary>
/// Extensiones para leer datos del usuario autenticado.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Intenta obtener el id del usuario autenticado. El claim "sub" del JWT puede llegar como
    /// NameIdentifier (mapeo por defecto de ASP.NET Core) o como "sub".
    /// </summary>
    /// <param name="usuario">El usuario de la petición actual</param>
    /// <param name="idUsuario">Aquí se guarda el id si se logra obtener</param>
    /// <returns>Verdadero si se obtuvo el id, falso de lo contrario</returns>
    public static bool TryObtenerIdUsuario(this ClaimsPrincipal usuario, out int idUsuario)
    {
        var sub = usuario.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? usuario.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(sub, out idUsuario);
    }
}
