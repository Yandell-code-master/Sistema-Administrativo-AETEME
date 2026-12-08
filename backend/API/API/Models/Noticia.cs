namespace API.Models;

public sealed class Noticia
{
    public int IdNoticia { get; set; }

    public int IdCategoriaNoticia { get; set; }

    public CategoriaNoticia CategoriaNoticia { get; set; } = null!;

    public int IdEstadoNoticia { get; set; }

    public EstadoNoticia EstadoNoticia { get; set; } = null!;

    public string Titulo { get; set; } = null!;

    public string Cuerpo { get; set; } = null!;

    /// <summary>Futura si la noticia está Programada; null mientras es un Borrador.</summary>
    public DateTime? FechaPublicacion { get; set; }

    public string? RutaImagenDestacada { get; set; }

    /// <summary>Eliminación lógica: false = desactivada y retirada del portal público.</summary>
    public bool Activo { get; set; } = true;

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaModificacion { get; set; }
}
