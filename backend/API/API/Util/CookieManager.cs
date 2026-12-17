using Microsoft.AspNetCore.Authentication.Cookies;

namespace API.Util
{
    /// <summary>
    /// Encargada de manajar toda la administracion de las cookies de las peticiones
    /// </summary>
    public class CookieManager (
        IHostEnvironment environment)
    {
        public const string RefreshCookieName = "aeteme_refresh";
        public const string AccessCookieName = "aeteme_access";
        public readonly TimeSpan RefreshCookieLifetime = TokenService.RefreshTokenSlidingLifetime;
        public readonly TimeSpan AccessCookieLifetime = TokenService.AccessTokenLifetime;

        /// <summary>
        /// Borra las cookies de la peticion recibida
        /// </summary>
        /// <param name="Response">la referencia a la peticion a la que se le desea eliminar las cookies</param>
        public void DeleteAuthCookies(HttpResponse Response)
        {
            Response.Cookies.Delete(AccessCookieName, BuildCookieOptions("/api", AccessCookieLifetime));
            Response.Cookies.Delete(RefreshCookieName, BuildCookieOptions("/api/auth", RefreshCookieLifetime));
        }

        /// <summary>
        /// Agrega las cookies a la respuesta que se devolvera
        /// </summary>
        /// <param name="accessToken"></param>
        /// <param name="refreshToken"></param>
        /// <param name="Response">La respuesta que se le da a la peticion que se esta atendiendo</param>
        public void AppendAuthCookies(string accessToken, string refreshToken, HttpResponse Response)
        {
            // Esta cookie viaja a cualquier peticion que inicie con /api.
            Response.Cookies.Append(AccessCookieName, accessToken, BuildCookieOptions("/api", AccessCookieLifetime));

            // Esto signfica que la cookies solo viaja cuando se hace una peticion a /api/auth
            Response.Cookies.Append(RefreshCookieName, refreshToken, BuildCookieOptions("/api/auth", RefreshCookieLifetime));
        }

        /// <summary>
        /// Construye las opciones de la cookie.
        /// </summary>
        /// <param name="path">El path define a que peticiones especificamente se enviaran las cookies, si la peticion es cualquier que inicie con el string path entonces se manda.</param>
        /// <param name="maxAge">Es el tiempo maximo que la cookie va a vivir en el navegador.</param>
        public CookieOptions BuildCookieOptions(string path, TimeSpan maxAge) => new()
        {
            // No permite que la cookie sea accedida desde JavaScript.
            HttpOnly = true,
            Secure = environment.IsProduction(),
            // El origen y el destino de la peticion deben ser el mismo dominio registrable para que el navegador envie la cookie.
            SameSite = SameSiteMode.Strict,
            IsEssential = true,
            Path = path,
            MaxAge = maxAge
        };
    }
}
