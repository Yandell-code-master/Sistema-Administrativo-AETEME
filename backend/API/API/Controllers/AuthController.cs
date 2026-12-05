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
[EnableRateLimiting("auth")]
public sealed class AuthController(AuthService authService, IHostEnvironment environment) : ControllerBase
{
    private const string RefreshCookieName = "aeteme_refresh";
    private const string AccessCookieName = "aeteme_access";
    private static readonly TimeSpan RefreshCookieLifetime = TokenService.RefreshTokenSlidingLifetime;
    private static readonly TimeSpan AccessCookieLifetime = TokenService.AccessTokenLifetime;

    [HttpPost("login")]
    public async Task<IActionResult> IniciarSesion(
        [FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var resultado = await authService.IniciarSesionAsync(request, cancellationToken);
        if (resultado is null)
        {
            return Unauthorized(new { mensaje = "Correo o contraseña incorrectos." });
        }

        AppendAuthCookies(resultado.AccessToken, resultado.RefreshToken);
        return Ok(resultado.Response);
    }

    [HttpPost("renovar")]
    public async Task<IActionResult> RenovarSesion(CancellationToken cancellationToken)
    {
        var token = Request.Cookies[RefreshCookieName];
        if (string.IsNullOrEmpty(token))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await authService.RenovarAsync(token, cancellationToken);
        if (resultado is null)
        {
            DeleteAuthCookies();
            return Unauthorized(new { mensaje = "La sesión expiró. Inicie sesión nuevamente." });
        }

        AppendAuthCookies(resultado.AccessToken, resultado.RefreshToken);
        return Ok(resultado.Response);
    }

    [Authorize]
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
