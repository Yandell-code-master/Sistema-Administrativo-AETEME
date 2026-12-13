using API.Dtos;
using API.Services;
using API.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace API.Controllers;

/// <summary>
/// Clase controlador que recibe todas la peticiones que tienen que ver con la administracion del usuario
/// </summary>
/// <param name="registroService">objeto que contiene logica de negocio de registro</param>
/// <param name="usuariosService">objeto que contiene logica de negocio de la administracion de los usuarios</param>
[ApiController]
[Route("api/[controller]")]
public sealed class UsuariosController(
    RegistroService registroService,
    UsuariosService usuariosService,
    CookieManager cookieManager) : ControllerBase
{

    /// <summary>
    /// Lista todos los usuarios administradores
    /// </summary>
    /// <param name="cancellationToken"></param>
    /// <returns>Una respuesta HTTP con los usuario en el cuerpo</returns>
    [Authorize(Roles = "SuperAdministrador")]
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioListadoResponse>>> Listar(
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var idUsuarioActor))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var usuarios = await usuariosService.ListarAsync(idUsuarioActor, cancellationToken);
        return Ok(usuarios);
    }

    /// <summary>
    /// Nos permite eliminar un usuario de forma logica
    /// </summary>
    /// <param name="id">El ID del usuario que vamos a eliminar</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [Authorize(Roles = "SuperAdministrador")]
    [HttpDelete("delete/{id:int}")]
    public async Task<IActionResult> DarDeBaja(int id, CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var idUsuarioActor))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await usuariosService.DarDeBajaAsync(id, idUsuarioActor, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="request">La informacion necesario para hacer el registro</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    [Authorize(Roles = "SuperAdministrador")]
    [EnableRateLimiting("registro")]
    [HttpPost]
    public async Task<IActionResult> RegistrarAdministrador(
        [FromBody] RegistrarAdministradorRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var idUsuarioActor))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await registroService.RegistrarAdministradorAsync(request, idUsuarioActor, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return StatusCode(StatusCodes.Status201Created, resultado.Datos);
    }

    [EnableRateLimiting("registro")]
    [HttpPost("reenviar-verificacion")]
    public async Task<IActionResult> ReenviarVerificacion(
        [FromBody] ReenviarVerificacionRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var idUsuarioActor))
        {
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        var resultado = await registroService.ReenviarVerificacionAsync(request.Correo, idUsuarioActor, cancellationToken);
        return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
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

        var resultado = await usuariosService.ActualizarPerfilAsync(idUsuario, request, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }

    /// <summary>
    /// Intenta obtener el id del usuario que esta actualmente iniciado
    /// </summary>
    /// <param name="idUsuario">Le puede modificar el valor externo y en este parametro se inserta el id del usuario si es que se obtiene</param>
    /// <returns>Verdadeo si lo obtiene, falso de lo contrario</returns>
    private bool TryGetUserId(out int idUsuario)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(sub, out idUsuario);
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

        PerfilDTO? usuario = await usuariosService.ObtenerPerfilAsync(idUsuario, cancellationToken);
        if (usuario is null)
        {
            cookieManager.DeleteAuthCookies(Response);
            return Unauthorized(new { mensaje = "No hay sesión activa." });
        }

        return Ok(usuario);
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

        var resultado = await usuariosService.CambiarContrasenaAsync(
            idUsuario, request, refreshToken, cancellationToken);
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

        var resultado = await usuariosService.DarDeBajaPropiaAsync(idUsuario, request, cancellationToken);
        if (!resultado.Ok)
        {
            return StatusCode(resultado.StatusCode, new { mensaje = resultado.Mensaje });
        }

        return NoContent();
    }
}
