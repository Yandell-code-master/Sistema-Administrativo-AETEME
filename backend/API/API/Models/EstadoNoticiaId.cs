namespace API.Models;

/// <summary>
/// Id fijos de la tabla EstadoNoticia (se cargan como datos iniciales en la migración). Permiten que
/// el código y las restricciones de la base hablen de estados sin consultar el catálogo.
/// </summary>
public static class EstadoNoticiaId
{
    public const int Borrador = 1;
    public const int Programada = 2;
    public const int Publicada = 3;
    public const int Archivada = 4;

    public static readonly IReadOnlyList<(int Id, string Nombre)> Todos =
    [
        (Borrador, "Borrador"),
        (Programada, "Programada"),
        (Publicada, "Publicada"),
        (Archivada, "Archivada")
    ];

    public static string Nombre(int idEstado) =>
        Todos.FirstOrDefault(estado => estado.Id == idEstado).Nombre ?? "Desconocido";

    /// <summary>Busca el estado por su nombre sin distinguir mayúsculas.</summary>
    public static bool TryObtenerId(string? nombre, out int idEstado)
    {
        var buscado = nombre?.Trim();
        foreach (var (id, texto) in Todos)
        {
            if (string.Equals(texto, buscado, StringComparison.OrdinalIgnoreCase))
            {
                idEstado = id;
                return true;
            }
        }

        idEstado = 0;
        return false;
    }
}
