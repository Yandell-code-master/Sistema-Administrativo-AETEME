namespace API.Models;

/// <summary>
/// Catálogo de estados del flujo de publicación de una noticia: Borrador, Programada, Publicada y
/// Archivada. Los valores y sus Id son fijos y el código los referencia con <see cref="EstadoNoticiaId"/>.
/// </summary>
public sealed class EstadoNoticia
{
    public int IdEstadoNoticia { get; set; }

    public string Nombre { get; set; } = null!;

    public ICollection<Noticia> Noticias { get; set; } = [];
}
