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
using API.Models;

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
    CookieManager cookieManager) : ControllerBase
{    
    /// <summary>
    /// Autentica a un usuario, si las credenciales son correctas. Pasa por medio de cookies un acces token y un refresh token y por el cuerpo de la respueta pasa al usuario.
    /// </summary>
    /// <param name="request">Los datos de inicio de sesión, los cuales se obtienen del cuerpo de la solicitud gracias al atributo [FromBody].</param>
    /// <param name="cancellationToken">El token de cancelación, sirve para que se cancele el codigo si es que ya no tiene sentido seguir..</param>
    /// <returns>Una respuesta HTTP con los datos del usuario que inicia sesion</returns>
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

        cookieManager.AppendAuthCookies(resultado.Datos.AccessToken, resultado.Datos.RefreshToken, Response);
        return Ok( new { resultado.Datos.usuario, resultado.Datos.ExpiresIn } );
    }

    /// <summary>
    /// Renueva la sesion
    /// </summary>
    /// <returns>Una respuesta con los datos del usuario que se acaba de renovar con el y ademas los nuevo tokens tanto el access como el refresh van por cookies </returns>
    [EnableRateLimiting("auth-renovacion")]
    [HttpPost("renovar")]
    public async Task<IActionResult> RenovarSesion(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[CookieManager.RefreshCookieName];
        if (string.IsNullOrEmpty(refreshToken))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.RenovarAsync(refreshToken, cancellationToken);
        if (resultado.Tipo == AuthResultadoTipo.CorreoNoVerificado)
        {
            cookieManager.DeleteAuthCookies(Response);
            return StatusCode(StatusCodes.Status403Forbidden,
                new { mensaje = "Debe verificar su correo antes de iniciar sesión." });
        }

        if (resultado.Tipo != AuthResultadoTipo.Exito || resultado.Datos is null)
        {
            cookieManager.DeleteAuthCookies(Response);
            return Unauthorized(new { mensaje = "La sesión expiró. Inicie sesión nuevamente." });
        }

        cookieManager.AppendAuthCookies(resultado.Datos.AccessToken, resultado.Datos.RefreshToken, Response);
        return Ok(new {resultado.Datos.usuario, resultado.Datos.ExpiresIn});
    }


    /// <summary>
    /// Cierra la sesion del usuario
    /// </summary>
    /// <returns>Una respuesta sin contenido despues de haber cerrado la sesion</returns>
    [Authorize]
    [DisableRateLimiting]
    [HttpPost("cerrar")]
    public async Task<IActionResult> CerrarSesion(CancellationToken cancellationToken)
    {
        var refreshToken = Request.Cookies[CookieManager.RefreshCookieName];
        if (!string.IsNullOrEmpty(refreshToken))
        {
            await authService.CerrarSesionAsync(refreshToken, cancellationToken);
        }

        cookieManager.DeleteAuthCookies(Response);
        return NoContent();
    }


    /// <summary>
    /// Nos da la infomracion del usuario activo
    /// </summary>
    /// <returns>Un UsuarioDTO con la informacion del Usuario Activo</returns>
    [Authorize]
    [DisableRateLimiting]
    [HttpGet("yo")]
    public async Task<IActionResult> ObtenerUsuarioActual(CancellationToken cancellationToken)
    {
        // Obtiene el identificador del usuario desde el JWT
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Lo convierte en un int y lo guarda en idUsuario
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        UsuarioDTO? usuario = await authService.ObtenerUsuarioActualAsync(idUsuario, cancellationToken);
        if (usuario is null)
        {
            cookieManager.DeleteAuthCookies(Response);
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        return Ok(usuario);
    }

    /// <summary>
    /// Nos entregala informacion del perfil del usuario que esta iniciado en el momento de la peticion
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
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

        PerfilDTO? usuario = await authService.ObtenerPerfilAsync(idUsuario, cancellationToken);
        if (usuario is null)
        {
            cookieManager.DeleteAuthCookies(Response);
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        return Ok(usuario);
    }

    
    /// <summary>
    /// Nos permite acutalizar la informacion del perfil de un usuario
    /// </summary>
    /// <param name="request">La informacion nueva que el usuario quiere actualizar</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [Authorize] // El autorize sin el rol significa que solo puede usar el endpoint quien este autenticado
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
    
    /// <summary>
    /// Nos permite actualizar la contraseña del usuario
    /// </summary>
    /// <param name="request">La informacion con la contraseña nueva y la actual</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Una respuesta sin contenido en el caso de que se haya hecho el cambio adecuado</returns>
    [Authorize]
    [DisableRateLimiting]
    [HttpPut("perfil/contrasena")]
    public async Task<IActionResult> CambiarContrasena(
        [FromBody] CambiarContrasenaRequest request,
        CancellationToken cancellationToken)
    {
        string? refreshToken = Request.Cookies[CookieManager.RefreshCookieName];

        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.CambiarContrasenaAsync(
            idUsuario, request,refreshToken , cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }


    /// <summary>
    /// Da de baja la cuenta del usuario que esta iniciado en el momento de la peticion
    /// </summary>
    /// <param name="request">La contraseña actual para poder confimar la eliminacion de la cuenta</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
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

    /// <summary>
    /// Verifica el correo electronico de un usuario
    /// </summary>
    /// <param name="request">La informacion necesaria para verificar el correo</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [AllowAnonymous]
    [EnableRateLimiting("auth-verificacion")]
    [HttpPost("verificar")]
    public async Task<IActionResult> VerificarCorreo(
        [FromBody] VerificarCorreoRequest request, CancellationToken cancellationToken)
    {
        var resultado = await registroService.VerificarCorreoAsync(request.TokenVerificacionCorreo, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return Ok(new { mensaje = resultado.Mensaje });
    }
}
