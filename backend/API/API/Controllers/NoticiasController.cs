using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using API.Dtos;
using API.Services;
using API.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using API.enums;
using API.TipoRespuestas.RespuestasNoticias;

namespace API.Controllers;

/// <summary>
/// Contoller que recibe las peticiones para la dministracion de las noticias
/// </summary>
/// <param name="imagenService">El objeto que se encarga de la administracion de las imagenes: guardar, leer y validar</param>
/// <param name="noticiaService">El objeto encargado de toda la logica de negocio para la administracion de las noticias</param>
/// <param name="pdfService">El objeto encargado de crear pdf</param>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public sealed class NoticiasController(
    NoticiaService noticiaService, ImagenService imagenService, NoticiaPdfService pdfService) : ControllerBase
{

    /// <summary>
    /// 
    /// </summary>
    /// <param name="filtro">Los filtros aplicados</param>
    /// <returns>Respuesta HTTP Ok con las noticias</returns>
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] NoticiaFiltroRequest filtro, CancellationToken cancellationToken)
    {
        var pagina = await noticiaService.ListarAsync(filtro, cancellationToken);
        return Ok(pagina);
    }

    [HttpGet("resumen")]
    public async Task<IActionResult> ObtenerResumen(CancellationToken cancellationToken)
    {
        var resumen = await noticiaService.ObtenerResumenAsync(cancellationToken);
        return Ok(resumen);
    }

    /// <summary>Categorías del catálogo. Es información pública, igual para el portal y el panel.</summary>
    [AllowAnonymous]
    [HttpGet("categorias")]
    public async Task<IActionResult> ListarCategorias(CancellationToken cancellationToken)
    {
        var categorias = await noticiaService.ListarCategoriasAsync(cancellationToken);
        return Ok(categorias);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id, CancellationToken cancellationToken)
    {
        var noticia = await noticiaService.ObtenerAsync(id, cancellationToken);
        if (noticia is null)
        {
            return NotFound(new { mensaje = "La noticia no existe." });
        }

        return Ok(noticia);
    }

    [HttpPost]
    public async Task<IActionResult> Crear(
        [FromBody] NoticiaRequest request, CancellationToken cancellationToken)
    {
        if (!TryObtenerIdUsuario(out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No se pudo identificar al usuario." });
        }

        var resultado = await noticiaService.CrearAsync(request, idUsuario, cancellationToken);
        if (resultado.Tipo == TipoResultadoNoticia.Ok)
        {
            var creada = resultado.Noticia!;
            return CreatedAtAction(nameof(Obtener), new { id = creada.IdNoticia }, creada);
        }

        return RespuestaDeError(resultado);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Actualizar(
        int id, [FromBody] NoticiaRequest request, CancellationToken cancellationToken)
    {
        if (!TryObtenerIdUsuario(out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No se pudo identificar al usuario." });
        }

        var resultado = await noticiaService.ActualizarAsync(id, request, idUsuario, cancellationToken);
        if (resultado.Tipo == TipoResultadoNoticia.Ok)
        {
            return Ok(resultado.Noticia);
        }

        return RespuestaDeError(resultado);
    }

    /// <summary>Eliminación lógica: retira la noticia del portal público y la conserva en el sistema.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken cancellationToken)
    {
        if (!TryObtenerIdUsuario(out var idUsuario))
        {
            return Unauthorized(new { mensaje = "No se pudo identificar al usuario." });
        }

        var existe = await noticiaService.DesactivarAsync(id, idUsuario, cancellationToken);
        if (!existe)
        {
            return NotFound(new { mensaje = "La noticia no existe." });
        }

        return NoContent();
    }

    /// <summary>Descarga la noticia en PDF (RF-SN-01.01.05). Permite cualquier estado.</summary>
    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> DescargarPdf(int id, CancellationToken cancellationToken)
    {
        var noticia = await noticiaService.ObtenerAsync(id, cancellationToken);
        if (noticia is null)
        {
            return NotFound(new { mensaje = "La noticia no existe." });
        }

        var pdf = await pdfService.GenerarAsync(
            noticia.Titulo, noticia.Cuerpo, noticia.Categoria,
            noticia.FechaPublicacion, noticia.RutaImagenDestacada, cancellationToken);

        return File(pdf, "application/pdf", $"noticia-{id}.pdf");
    }

    /// <summary>
    /// Sube la imagen destacada (PNG o JPG, máximo 2 MB) y devuelve la ruta que luego se envía en
    /// RutaImagenDestacada al crear o modificar la noticia. Campo de formulario: archivo.
    /// </summary>
    [HttpPost("imagen")]
    [RequestSizeLimit(3 * 1024 * 1024)]
    public async Task<IActionResult> SubirImagen(IFormFile archivo, CancellationToken cancellationToken)
    {
        var (ruta, error) = await imagenService.GuardarAsync(
            archivo, ImagenService.CarpetaNoticias, cancellationToken);

        if (ruta is null)
        {
            return BadRequest(new { mensaje = error });
        }

        return Ok(new ImagenResponse { Ruta = ruta });
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="resultado"></param>
    /// <returns></returns>
    private IActionResult RespuestaDeError(ResultadoNoticia resultado)
    {
        switch (resultado.Tipo)
        {
            case TipoResultadoNoticia.NoEncontrada:
                return NotFound(new { mensaje = "La noticia no existe." });

            case TipoResultadoNoticia.Desactivada:
                return Conflict(new { mensaje = "La noticia está desactivada y no puede modificarse." });

            default:
                return ValidationProblem(new ValidationProblemDetails(resultado.Errores!)
                {
                    Status = StatusCodes.Status400BadRequest
                });
        }
    }

    // El claim "sub" del JWT puede llegar como NameIdentifier (mapeo por defecto de ASP.NET Core) o como "sub".
    private bool TryObtenerIdUsuario(out int idUsuario)
    {
        var valor = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(valor, out idUsuario);
    }
}
