using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using API.Dtos;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using API.enums;
using API.Util;
using API.TipoRespuestas.RespuestasAutenticacion;

namespace API.Controllers;

/// <summary>
/// Clase que recibe las peticiones relacionadas con la autenticación.
/// </summary>
/// <param name="authService">Servicio que contiene la lógica de negocio relacionada con la autenticación.</param>
/// <param name="registroService">Servicio que contiene la lógica de negocio relacionada con el registro de usuarios.</param>
/// <param name="environment">Informacion sobre el entorno de ejecucion.</param>
[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    AuthService authService,
    RegistroService registroService,
    IHostEnvironment environment) : ControllerBase
{
    // Nombres de las cookies
    private const string RefreshCookieName = "aeteme_refresh";
    private const string AccessCookieName = "aeteme_access";
    
    // Tiempo de vida de los tokens
    private static readonly TimeSpan RefreshCookieLifetime = TokenService.RefreshTokenSlidingLifetime;
    private static readonly TimeSpan AccessCookieLifetime = TokenService.AccessTokenLifetime;
     
    /// <summary>
    /// Autentica a un usuario, si las credenciales son correctas pasa por medio de cookies un acces token y un refresh token y por el cuerpo de la respueta pasa al usuario.
    /// </summary>
    /// <param name="request">Los datos de inicio de sesión, los cuales se obtienen del cuerpo de la solicitud gracias al atributo [FromBody].</param>
    /// <param name="cancellationToken">El token de cancelación, sirve para que se cancele el codigo si es que ya no tiene sentido seguir..</param>
    [EnableRateLimiting("auth")] // Limita la cantidad de intentos con la politica auth
    [HttpPost("login")]
    public async Task<IActionResult> IniciarSesion(
        [FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        AuthResultado resultado = await authService.IniciarSesionAsync(request, cancellationToken);
        if (resultado.Tipo == AuthResultadoTipo.CorreoNoVerificado)
        {
            return StatusCode(StatusCodes.Status403Forbidden,
                new { mensaje = "Debe verificar su correo antes de iniciar sesión." });
        }

        if (resultado.Tipo != AuthResultadoTipo.Exito || resultado.Datos is null)
        {
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos." });
        }

        AppendAuthCookies(resultado.Datos.AccessToken, resultado.Datos.RefreshToken);
        return Ok( new { resultado.Datos.usuario, resultado.Datos.ExpiresIn } );
    }

    // summary
    // <summary>
    // Renueva la sesión de un usuario.
    // <returns>Devuelve un objeto con el nuevo access token y refresh token.</returns>
    [EnableRateLimiting("auth-renovacion")]
    [HttpPost("renovar")]
    public async Task<IActionResult> RenovarSesion(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.RenovarAsync(token, cancellationToken);
        if (resultado.Tipo == AuthResultadoTipo.CorreoNoVerificado)
        {
            DeleteAuthCookies();
            return StatusCode(StatusCodes.Status403Forbidden,
                new { mensaje = "Debe verificar su correo antes de iniciar sesión." });
        }

        if (resultado.Tipo != AuthResultadoTipo.Exito || resultado.Datos is null)
        {
            DeleteAuthCookies();
            return Unauthorized(new { mensaje = "La sesión expiró. Inicie sesión nuevamente." });
        }

        AppendAuthCookies(resultado.Datos.AccessToken, resultado.Datos.RefreshToken);
        return Ok(new {resultado.Datos.usuario, resultado.Datos.ExpiresIn});
    }

    [Authorize]
    [DisableRateLimiting]
    [HttpPost("cerrar")]
    public async Task<IActionResult> CerrarSesion(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];
        if (!string.IsNullOrEmpty(token))
        {
            await authService.CerrarSesionAsync(token, cancellationToken);
        }

        DeleteAuthCookies();
        return NoContent();
    }

    [Authorize]
    [DisableRateLimiting]
    [HttpGet("yo")]
    public async Task<IActionResult> ObtenerUsuarioActual(CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        UsuarioDTO? usuario = await authService.ObtenerUsuarioActualAsync(idUsuario, cancellationToken);
        if (usuario is null)
        {
            DeleteAuthCookies();
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        return Ok(usuario);
    }

    [Authorize]
    [DisableRateLimiting]
    [HttpGet("perfil")]
    public async Task<ActionResult<PerfilDTO>> ObtenerPerfil(CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var usuario = await authService.ObtenerPerfilAsync(idUsuario, cancellationToken);
        if (usuario is null)
        {
            DeleteAuthCookies();
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        return Ok(usuario);
    }

    [Authorize]
    [DisableRateLimiting]
    [HttpPut("perfil")]
    public async Task<IActionResult> ActualizarPerfil(
        [FromBody] ActualizarPerfilRequest request,
        CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.ActualizarPerfilAsync(idUsuario, request, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }

    [Authorize]
    [DisableRateLimiting]
    [HttpPut("perfil/contrasena")]
    public async Task<IActionResult> CambiarContrasena(
        [FromBody] CambiarContrasenaRequest request,
        CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.CambiarContrasenaAsync(
            idUsuario, request, Request.Cookies[RefreshCookieName], cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }

    [Authorize]
    [DisableRateLimiting]
    [HttpDelete("perfil")]
    public async Task<IActionResult> DarDeBaja(
        [FromBody] DarDeBajaRequest request,
        CancellationToken cancellationToken)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.DarDeBajaPropiaAsync(idUsuario, request, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }

    [AllowAnonymous]
    [EnableRateLimiting("auth-verificacion")]
    [HttpPost("verificar")]
    public async Task<IActionResult> VerificarCorreo(
        [FromBody] VerificarCorreoRequest request, CancellationToken cancellationToken)
    {
        var resultado = await registroService.VerificarCorreoAsync(request.Token, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return Ok(new { mensaje = resultado.Mensaje });
    }

    private void AppendAuthCookies(string accessToken, string refreshToken)
    {
        // Esta cookie viaja a cualquier peticion que inicie con /api.
        Response.Cookies.Append(AccessCookieName, accessToken, BuildCookieOptions("/api", AccessCookieLifetime));
        
        // Esto signfica que la cookies solo viaja cuando se hace una peticion a /api/auth
        Response.Cookies.Append(RefreshCookieName, refreshToken, BuildCookieOptions("/api/auth", RefreshCookieLifetime));
    }

    private void DeleteAuthCookies()
    {
        Response.Cookies.Delete(AccessCookieName, BuildCookieOptions("/api", AccessCookieLifetime));
        Response.Cookies.Delete(RefreshCookieName, BuildCookieOptions("/api/auth", RefreshCookieLifetime));
    }

    // <summary>
    // Construye las opciones de la cookie.
    // </summary>
    /// <param name="path">El path define a que peticiones especificamente se enviaran las cookies, si la peticion es cualquier que inicie con el string path entonces se manda.</param>
    /// <param name="maxAge">Es el tiempo maximo que la cookie va a vivir en el navegador.</param>
    private CookieOptions BuildCookieOptions(string path, TimeSpan maxAge) => new()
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
