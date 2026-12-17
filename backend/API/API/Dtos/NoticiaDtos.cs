using System.ComponentModel.DataAnnotations;

namespace API.Dtos;

/// <summary>Cuerpo de POST y PUT /api/noticias.</summary>
public sealed class NoticiaRequest
{
    [Required]
    [MaxLength(200)]
    public string Titulo { get; set; } = null!;

    [Required]
    [MaxLength(50000)]
    public string Cuerpo { get; set; } = null!;

    /// <summary>Nombre de una categoría existente (ver GET /api/noticias/categorias).</summary>
    [Required]
    [MaxLength(80)]
    public string Categoria { get; set; } = null!;

    /// <summary>Borrador, Programada, Publicada o Archivada (no distingue mayúsculas).</summary>
    [Required]
    [MaxLength(20)]
    public string Estado { get; set; } = null!;

    /// <summary>
    /// Solo se lee cuando Estado es Programada (debe ser una fecha futura, en UTC). En los demás
    /// estados la fecha de publicación la asigna el servidor.
    /// </summary>
    public DateTime? FechaPublicacion { get; set; }

    /// <summary>Ruta devuelta por POST /api/noticias/imagen.</summary>
    [MaxLength(300)]
    public string? RutaImagenDestacada { get; set; }
}

/// <summary>
/// Objeto DTO con los datos del filtro para las noticias
/// </summary>
public sealed class NoticiaFiltroRequest
{
    /// <summary>Texto a buscar en el título y en el contenido (no distingue mayúsculas).</summary>
    [MaxLength(100)]
    public string? Termino { get; set; }

    [MaxLength(80)]
    public string? Categoria { get; set; }

    /// <summary>Desactivada muestra las noticias dadas de baja; los demás valores, las activas en ese estado.</summary>
    [RegularExpression(
        "(?i)^(Borrador|Programada|Publicada|Archivada|Desactivada)$",
        ErrorMessage = "El estado debe ser Borrador, Programada, Publicada, Archivada o Desactivada.")]
    public string? Estado { get; set; }

    /// <summary>Fecha de publicación desde (AAAA-MM-DD, hora de Costa Rica).</summary>
    public DateOnly? Desde { get; set; }

    /// <summary>Fecha de publicación hasta, incluida (AAAA-MM-DD, hora de Costa Rica).</summary>
    public DateOnly? Hasta { get; set; }

    [Range(1, 100000)]
    public int Pagina { get; set; } = 1;

    [Range(1, 50)]
    public int PorPagina { get; set; } = 10;
}

/// <summary>Parámetros de consulta de GET /api/publico/noticias.</summary>
public sealed class NoticiaPublicaFiltroRequest
{
    [MaxLength(100)]
    public string? Termino { get; set; }

    [MaxLength(80)]
    public string? Categoria { get; set; }

    public DateOnly? Desde { get; set; }

    public DateOnly? Hasta { get; set; }

    [Range(1, 100000)]
    public int Pagina { get; set; } = 1;

    [Range(1, 50)]
    public int PorPagina { get; set; } = 9;
}

/// <summary>
/// Objeto DTO que tiene toda la informacion necesaria que debe tener una noticia
/// </summary>
public sealed class NoticiaResponse
{
    public required int IdNoticia { get; init; }
    public required string Titulo { get; init; }
    public required string Cuerpo { get; init; }
    public required string Categoria { get; init; }
    public required string Estado { get; init; }
    public DateTime? FechaPublicacion { get; init; }
    public string? RutaImagenDestacada { get; init; }
    public required bool Activo { get; init; }
    public required DateTime FechaCreacion { get; init; }
    public DateTime? FechaModificacion { get; init; }
}

/// <summary>
/// El objeto DTO para mostrar la noticia listada en la pagina, esta lleva un extracto en vez del cuerpo del contenido completo
/// </summary>
public sealed class NoticiaListadoResponse
{
    public required int IdNoticia { get; init; }
    public required string Titulo { get; init; }
    public required string Extracto { get; init; }
    public required string Categoria { get; init; }
    public required string Estado { get; init; }
    public DateTime? FechaPublicacion { get; init; }
    public string? RutaImagenDestacada { get; init; }
    public required bool Activo { get; init; }
    public required DateTime FechaCreacion { get; init; }
    public DateTime? FechaModificacion { get; init; }
}

/// <summary>Totales para las tarjetas del listado. Las cuatro primeras cuentan solo noticias activas.</summary>
public sealed class NoticiaResumenResponse
{
    public required int Borradores { get; init; }
    public required int Programadas { get; init; }
    public required int Publicadas { get; init; }
    public required int Archivadas { get; init; }
    public required int Desactivadas { get; init; }
}

/// <summary>Tarjeta de noticia del portal público.</summary>
public sealed class NoticiaPublicaListadoResponse
{
    public required int IdNoticia { get; init; }
    public required string Titulo { get; init; }
    public required string Extracto { get; init; }
    public required string Categoria { get; init; }
    public required DateTime FechaPublicacion { get; init; }
    public string? RutaImagenDestacada { get; init; }
}

/// <summary>Noticia completa del portal público.</summary>
public sealed class NoticiaPublicaResponse
{
    public required int IdNoticia { get; init; }
    public required string Titulo { get; init; }
    public required string Cuerpo { get; init; }
    public required string Categoria { get; init; }
    public required DateTime FechaPublicacion { get; init; }
    public string? RutaImagenDestacada { get; init; }
}

/// <summary>
/// Respuesta al subir una imagen: la ruta que se envía al guardar la noticia.
/// </summary>
public sealed class ImagenResponse
{
    public required string Ruta { get; init; }
}
