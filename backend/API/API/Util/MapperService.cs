using API.Dtos;
using API.Models;
using API.Util;

namespace API.Util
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

        /// <summary>
        /// Mapea los datos de una noticia a los de la clase NoticiaListadoResponse
        /// </summary>
        /// <param name="noticia">La noticia que contiene los datos que se mapearan a la NoticiaListadoResponse</param>
        /// <returns>El objeto NoticiaListadoResponse con su datos mapeados desde la noticia</returns>
        public static NoticiaListadoResponse ToListadoNoticiaResponse(Noticia noticia) => new()
        {
            IdNoticia = noticia.IdNoticia,
            Titulo = noticia.Titulo,
            Extracto = noticia.ObtenerExtractoDelCuerpo(),
            Categoria = noticia.CategoriaNoticia.Nombre,
            Estado = EstadoNoticiaId.Nombre(noticia.IdEstadoNoticia),
            FechaPublicacion = noticia.FechaPublicacion,
            RutaImagenDestacada = noticia.RutaImagenDestacada,
            Activo = noticia.Activo,
            FechaCreacion = noticia.FechaCreacion,
            FechaModificacion = noticia.FechaModificacion
        };
    }
}
