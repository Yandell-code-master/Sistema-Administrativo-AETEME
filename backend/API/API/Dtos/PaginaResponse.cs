namespace API.Dtos;

/// <summary>Página de resultados de un listado con paginación del lado del servidor.</summary>
public sealed class PaginaResponse<T>
{
    public required IReadOnlyList<T> Items { get; init; }
    public required int Total { get; init; }
    public required int Pagina { get; init; }
    public required int PorPagina { get; init; }
    public required int TotalPaginas { get; init; }
}
