namespace API.Dtos;

/// <summary>
/// Clase que tiene los datos necesarios para mostrar una respuestas con diferentes ITEMS en la pagina web
/// </summary>
/// <typeparam name="T">El tipo de items que se van a mostrar</typeparam>
public sealed class PaginaResponse<T>
{
    /// <summary>
    /// La lista de ITEMS por ejemplo noticias
    /// </summary>
    public required IReadOnlyList<T> Items { get; init; }
    /// <summary>
    /// Total de items
    /// </summary>
    public required int Total { get; init; }

    public required int Pagina { get; init; }

    /// <summary>
    /// Cantidad de Items que trae cada pagina 
    /// </summary>
    public required int PorPagina { get; init; }
    public required int TotalPaginas { get; init; }
}
