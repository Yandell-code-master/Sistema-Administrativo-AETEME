using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace API.Util;

/// <summary>
/// Encargada de la generacin de PDF de las noticias
/// </summary>
/// <param name="imagenService">El objeto encargado de la administracion de las imagenes: guardar, leer y validar</param>
/// <param name="logger">Objeto encargado de hacer registro de eventos</param>
public sealed class NoticiaPdfService(ImagenService imagenService, ILogger<NoticiaPdfService> logger)
{
    /// <summary>
    /// Configuramos la licensia del QuestPDF a Community
    /// </summary>
    static NoticiaPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }
    
    /// <summary>
    /// Genera el PDF de una noticia (RF-SN-01.01.05). Si la imagen falla, el PDF se genera sin ella.
    /// </summary>
    /// <param name="titulo">Título</param>
    /// <param name="cuerpo">Contenido</param>
    /// <param name="categoria">Categoría</param>
    /// <param name="fechaPublicacion">Fecha de publicación, o null si no tiene</param>
    /// <param name="rutaImagen">Ruta de la imagen destacada, o null</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    /// <returns>El contenido del PDF</returns>
    public async Task<byte[]> GenerarAsync(
        string titulo,
        string cuerpo,
        string categoria,
        DateTime? fechaPublicacion,
        string? rutaImagen,
        CancellationToken cancellationToken = default)
    {
        // Obtenemos lo bytes que contiene la imagen
        var imagen = rutaImagen is null
            ? null
            : await imagenService.LeerAsync(rutaImagen, ImagenService.CarpetaNoticias, cancellationToken);
        
        try
        {
            return Construir(titulo, cuerpo, categoria, fechaPublicacion, imagen);
        }
        catch (Exception ex) when (imagen is not null)
        {
            // Una imagen dañada no debe impedir la descarga: se reintenta sin ella.
            logger.LogWarning(ex, "No se pudo incluir la imagen en el PDF; se genera sin imagen.");
            return Construir(titulo, cuerpo, categoria, fechaPublicacion, null);
        }
    }

    /// <summary>
    /// Construimos el documento
    /// </summary>
    /// <param name="titulo">Titulo de la noticia</param>
    /// <param name="cuerpo">Cuerpo de la noticia</param>
    /// <param name="categoria">Categoria de la noticia</param>
    /// <param name="fechaPublicacion">Fecha de publicacion de la noticia</param>
    /// <param name="imagen">Imagen de la noticia</param>
    /// <returns>Contenido del documento en array de bytes</returns>
    private static byte[] Construir(
        string titulo, string cuerpo, string categoria, DateTime? fechaPublicacion, byte[]? imagen)
    {
        
        string fechaFormateada = fechaPublicacion is { } fechaPublicacionVerificada // Se verifica que la fecha de publicacion no sea null y se guarda en la nueva variable
            ? FormateadorFecha.FormatearFecha(fechaPublicacionVerificada)
            : "Sin fecha de publicación";

        return Document.Create(documento =>
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(2, Unit.Centimetre);
                pagina.DefaultTextStyle(estilo => estilo.FontSize(11));

                pagina.Header().Text("Asociación Esparzana de Tenis de Mesa (AETEME)")
                    .FontSize(9)
                    .FontColor(Colors.Grey.Darken1);

                pagina.Content().PaddingVertical(12).Column(columna =>
                {
                    columna.Spacing(10);

                    columna.Item().Text(categoria.ToUpperInvariant())
                        .FontSize(9)
                        .Bold()
                        .FontColor(Colors.Red.Darken2);

                    columna.Item().Text(titulo).FontSize(20).Bold();

                    columna.Item().Text(fechaFormateada).FontSize(10).FontColor(Colors.Grey.Darken1);

                    if (imagen is not null)
                    {
                        columna.Item().Image(imagen).FitWidth();
                    }

                    columna.Item().Text(cuerpo).LineHeight(1.4f);
                });

                pagina.Footer().AlignCenter().Text(texto =>
                {
                    texto.DefaultTextStyle(estilo => estilo.FontSize(9).FontColor(Colors.Grey.Darken1));
                    texto.Span("Página ");
                    texto.CurrentPageNumber();
                    texto.Span(" de ");
                    texto.TotalPages();
                });
            });
        }).GeneratePdf();
    }

}
