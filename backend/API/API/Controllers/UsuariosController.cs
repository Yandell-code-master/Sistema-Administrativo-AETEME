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
[Authorize(Roles = "SuperAdministrador")]
public sealed class UsuariosController(RegistroService registroService) : ControllerBase
{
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

    private bool TryGetUserId(out int idUsuario)
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
                  ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(sub, out idUsuario);
    }
}
