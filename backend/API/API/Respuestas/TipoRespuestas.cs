using API.Dtos;
using API.enums;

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


}
