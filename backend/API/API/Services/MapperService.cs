using API.Dtos;
using API.Models;

namespace API.Services
{
    /// <summary>
    /// Se encarga de mapear clases a sus DTO correspondiente
    /// </summary>
    public class MapperService
    {
        /// <summary>
        /// Mapea los datos de un usuario a un UsuarioResponse
        /// </summary>
        /// <param name="usuario">El usuario a mapear</param>
        /// <returns>Un UsuarioResponse mapeado con los datos del usuairo</returns>
        public static UsuarioDTO ToUsuarioDTO(Usuario usuario) => new()
        {
            IdUsuario = usuario.IdUsuario,
            Rol = usuario.Rol.ToString(),
            NombreCompleto = usuario.NombreCompleto,
            Correo = usuario.Correo
        };

        /// <summary>
        /// Mapea los datos de un usuario a un PerfilDTO
        /// </summary>
        /// <param name="usuario">Usurio con el que vamos a mapear el PerfilDTO</param>
        /// <returns></returns>
        public static PerfilDTO ToPerfilResponse(Usuario usuario) => new()
        {
            IdUsuario = usuario.IdUsuario,
            Rol = usuario.Rol.ToString(),
            NombreCompleto = usuario.NombreCompleto,
            Correo = usuario.Correo,
            CorreoVerificado = usuario.CorreoVerificado,
            FechaCreacion = usuario.FechaCreacion
        };
    }
}
