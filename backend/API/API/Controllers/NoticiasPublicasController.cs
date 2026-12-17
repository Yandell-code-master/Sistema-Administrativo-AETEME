using API.Dtos;
using API.Services;
using API.Util;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace API.Controllers;

/// <summary>
/// Noticias del portal público: no exigen sesión y solo devuelven noticias activas, publicadas y con
/// fecha cumplida (RF-SN-01.01.06). Tienen límite de peticiones por IP.
/// </summary>
[ApiController]
[Route("api/publico/noticias")]
[AllowAnonymous]
[EnableRateLimiting("publico")]
public sealed class NoticiasPublicasController(
    NoticiaService noticiaService, NoticiaPdfService pdfService) : ControllerBase
{
    /// <summary>
    /// Noticias visibles en el portal (GET /api/publico/noticias).
    /// </summary>
    /// <param name="filtro">Filtros y paginación</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>200 con la página de noticias</returns>
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] NoticiaPublicaFiltroRequest filtro, CancellationToken cancellationToken)
    {
        var pagina = await noticiaService.ListarPublicasAsync(filtro, cancellationToken);
        return Ok(pagina);
    }

    /// <summary>
    /// Detalle público de una noticia (GET /api/publico/noticias/{id}).
    /// </summary>
    /// <param name="id">ID de la noticia</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>200 con la noticia o 404</returns>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> Obtener(int id, CancellationToken cancellationToken)
    {
        var noticia = await noticiaService.ObtenerPublicaAsync(id, cancellationToken);
        if (noticia is null)
        {
            return NotFound(new { mensaje = "La noticia no existe." });
        }

        return Ok(noticia);
    }

    /// <summary>Descarga en PDF de una noticia publicada.</summary>
    [HttpGet("{id:int}/pdf")]
    public async Task<IActionResult> DescargarPdf(int id, CancellationToken cancellationToken)
    {
        var noticia = await noticiaService.ObtenerPublicaAsync(id, cancellationToken);
        if (noticia is null)
        {
            return NotFound(new { mensaje = "La noticia no existe." });
        }

        var pdf = await pdfService.GenerarAsync(
            noticia.Titulo, noticia.Cuerpo, noticia.Categoria,
            noticia.FechaPublicacion, noticia.RutaImagenDestacada, cancellationToken);

        return File(pdf, "application/pdf", $"noticia-{id}.pdf");
    }
}
