using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using API.Dtos;
using API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AuthController(
    AuthService authService,
    RegistroService registroService,
    IHostEnvironment environment) : ControllerBase
{
    private const string RefreshCookieName = "aeteme_refresh";
    private const string AccessCookieName = "aeteme_access";
    private static readonly TimeSpan RefreshCookieLifetime = TokenService.RefreshTokenSlidingLifetime;
    private static readonly TimeSpan AccessCookieLifetime = TokenService.AccessTokenLifetime;

    [EnableRateLimiting("auth")]
    [HttpPost("login")]
    public async Task<IActionResult> IniciarSesion(
        [FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var resultado = await authService.IniciarSesionAsync(request, cancellationToken);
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
        return Ok(resultado.Datos.Response);
    }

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
        return Ok(resultado.Datos.Response);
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

        var usuario = await authService.ObtenerUsuarioActualAsync(idUsuario, cancellationToken);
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
    public async Task<ActionResult<PerfilResponse>> ObtenerPerfil(CancellationToken cancellationToken)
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
        Response.Cookies.Append(AccessCookieName, accessToken, BuildCookieOptions("/api", AccessCookieLifetime));
        Response.Cookies.Append(RefreshCookieName, refreshToken, BuildCookieOptions("/api/auth", RefreshCookieLifetime));
    }

    private void DeleteAuthCookies()
    {
        Response.Cookies.Delete(AccessCookieName, BuildCookieOptions("/api", AccessCookieLifetime));
        Response.Cookies.Delete(RefreshCookieName, BuildCookieOptions("/api/auth", RefreshCookieLifetime));
    }

    private CookieOptions BuildCookieOptions(string path, TimeSpan maxAge) => new()
    {
        HttpOnly = true,
        Secure = environment.IsProduction(),
        SameSite = SameSiteMode.Strict,
        IsEssential = true,
        Path = path,
        MaxAge = maxAge
    };
}
