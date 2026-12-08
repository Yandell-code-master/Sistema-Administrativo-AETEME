namespace API.Models;

/// <summary>
/// Catálogo de categorías para clasificar las noticias (por ejemplo Torneos o Comunicados).
/// Evita repetir el texto de la categoría en cada noticia.
/// </summary>
public sealed class CategoriaNoticia
{
    public int IdCategoriaNoticia { get; set; }

    public string Nombre { get; set; } = null!;

    public ICollection<Noticia> Noticias { get; set; } = [];
}
