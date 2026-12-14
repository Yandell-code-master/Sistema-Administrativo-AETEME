using API.Dtos;
using API.enums;
using API.Services;

namespace API.TipoRespuestas
{

    namespace RespuestasAutenticacion
    {

        /// <summary>
        /// Clase que encapsula los datos del resultado de una respuesta de autenticacion, ademas de los tokens generados.
        /// </summary>
        /// <param name="Response">Es un objeto que contiene los datos de la respuesta, puede ser nulo si el resultado no es exitoso</param>
        /// <param name="AccessToken">El token de acceso generado</param>
        /// <param name="RefreshToken">El token de refresco generado</param>
        public sealed record DataResponse(string AccessToken, string RefreshToken, UsuarioDTO usuario, int ExpiresIn);

        /// <summary>
        /// Esto es un tipo de clase especial, pensada para transportar datos, sealed no le permite heredar y record le da muchas cualidades importantes como igualdad por valor, constructor automatico.
        /// </summary>
        /// <param name="Tipo">Es un valor que viene de un enum que representa que tipo de resultado se obtuvo, este es un atributo</param>
        /// <param name="Datos">Es un objeto que contiene los datos de la respuesta, puede ser nulo si el resultado no es exitoso, este es un atributo</param>
        public sealed record AuthResultado(AuthResultadoTipo Tipo, DataResponse? Datos = null)
        {
            // Me devuelve un AuthResultado con el tipo Exito y con los datos que le pasemos.
            public static AuthResultado Exito(DataResponse datos) => new(AuthResultadoTipo.Exito, datos);
            public static AuthResultado CredencialesInvalidas() => new(AuthResultadoTipo.CredencialesInvalidas);
            public static AuthResultado CorreoNoVerificado() => new(AuthResultadoTipo.CorreoNoVerificado);
        }
    }

    namespace RespuestasUsuarios
    {
        /// <summary>
        /// Clase que nos permite representar los diferentes resultados posibles cuando se hace un registro de un usuario.
        /// </summary>
        /// <param name="Ok">Si el resultaod fue correcto o no</param>
        /// <param name="StatusCode">El status code</param>
        /// <param name="Mensaje">Un mesaje para dar contexto</param>
        /// <param name="Datos">Los datos del usuario si es que la respuesta lo requiere</param>
        public sealed record RegistroResultado(bool Ok, int StatusCode, string? Mensaje, RegistroUsuarioResponse? Datos)
        {
            public static RegistroResultado Exito(RegistroUsuarioResponse datos) => new(true, StatusCodes.Status201Created, null, datos);
            public static RegistroResultado Conflicto(string mensaje) => new(false, StatusCodes.Status409Conflict, mensaje, null);
            public static RegistroResultado Validacion(string mensaje) => new(false, StatusCodes.Status400BadRequest, mensaje, null);
        }
        
        /// <summary>
        /// Clase que representa el resultado de una operacion especifica
        /// </summary>
        /// <param name="Ok">Si el resultado es correcto o no</param>
        /// <param name="StatusCode">El codigo HTTP</param>
        /// <param name="Mensaje">El mensaje de contexto</param>
        public sealed record OperacionResultado(bool Ok, int StatusCode, string Mensaje)
        {
            public static OperacionResultado Exito(string mensaje) => new(true, StatusCodes.Status200OK, mensaje);
            public static OperacionResultado Aceptado(string mensaje) => new(true, StatusCodes.Status202Accepted, mensaje);
            public static OperacionResultado Eliminado(string mensaje) => new(true, StatusCodes.Status204NoContent, mensaje);
            public static OperacionResultado NoEncontrado(string mensaje) => new(false, StatusCodes.Status404NotFound, mensaje);
            public static OperacionResultado Conflicto(string mensaje) => new(false, StatusCodes.Status409Conflict, mensaje);
            public static OperacionResultado Invalido(string mensaje) => new(false, StatusCodes.Status400BadRequest, mensaje);
        }
    }

    namespace RespuestasNoticias{
        /// <summary>
        /// El objeto que contiene los datos de una respuesta dada a una peticion al modulo noticia
        /// </summary>
        public sealed class ResultadoNoticia
        {
            public required TipoResultadoNoticia Tipo { get; init; }
            public NoticiaResponse? Noticia { get; init; }
            public Dictionary<string, string[]>? Errores { get; init; }

            public static ResultadoNoticia Ok(NoticiaResponse noticia) =>
                new() { Tipo = TipoResultadoNoticia.Ok, Noticia = noticia };

            public static ResultadoNoticia ConErrores(Dictionary<string, string[]> errores) =>
                new() { Tipo = TipoResultadoNoticia.Invalida, Errores = errores };

            public static ResultadoNoticia NoExiste() => new() { Tipo = TipoResultadoNoticia.NoEncontrada };

            public static ResultadoNoticia EstaDesactivada() => new() { Tipo = TipoResultadoNoticia.Desactivada };
        }
    }
}
