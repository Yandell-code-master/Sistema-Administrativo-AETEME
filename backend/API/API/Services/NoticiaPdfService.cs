using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace API.Services;

/// <summary>
/// Genera el PDF de una noticia (RF-SN-01.01.05) con QuestPDF: categoría, título, fecha, imagen
/// destacada y contenido. QuestPDF es gratuito bajo su licencia Community.
/// </summary>
public sealed class NoticiaPdfService(ImagenService imagenService, ILogger<NoticiaPdfService> logger)
{
    private static readonly string[] Meses =
    [
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    ];

    // Costa Rica no tiene horario de verano: UTC-6 todo el año.
    private static readonly TimeSpan DesfaseCostaRica = TimeSpan.FromHours(-6);

    static NoticiaPdfService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public async Task<byte[]> GenerarAsync(
        string titulo,
        string cuerpo,
        string categoria,
        DateTime? fechaPublicacion,
        string? rutaImagen,
        CancellationToken cancellationToken = default)
    {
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

    private static byte[] Construir(
        string titulo, string cuerpo, string categoria, DateTime? fechaPublicacion, byte[]? imagen)
    {
        var fecha = fechaPublicacion is { } publicacion
            ? FormatearFecha(publicacion)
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

                    columna.Item().Text(fecha).FontSize(10).FontColor(Colors.Grey.Darken1);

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

    // Se escribe sin depender de la cultura del servidor (los contenedores pueden no traer es-CR).
    private static string FormatearFecha(DateTime fechaUtc)
    {
        var local = fechaUtc.ToUniversalTime() + DesfaseCostaRica;
        return $"{local.Day} de {Meses[local.Month - 1]} de {local.Year}";
    }
}
