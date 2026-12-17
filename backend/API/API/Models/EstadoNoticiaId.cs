namespace API.Models;

/// <summary>
/// 
/// </summary>
public static class EstadoNoticiaId
{
    public const int Borrador = 1;
    public const int Programada = 2;
    public const int Publicada = 3;
    public const int Archivada = 4;

    /// <summary>
    /// Todos los estados del catálogo con su ID.
    /// </summary>
    public static readonly IReadOnlyList<(int Id, string Nombre)> Todos =
    [
        (Borrador, "Borrador"),
        (Programada, "Programada"),
        (Publicada, "Publicada"),
        (Archivada, "Archivada")
    ];

    /// <summary>
    /// Devuelve el nombre de un estado a partir de su ID.
    /// </summary>
    public static string Nombre(int idEstado) =>
        Todos.FirstOrDefault(estado => estado.Id == idEstado).Nombre ?? "Desconocido";

    /// <summary>
    /// Busca el id de un tipo de estado con el nombre
    /// </summary>
    /// <param name="nombreEstadoBuscado">El nombre del tipo de estado del que buscamos el id</param>
    /// <param name="idEstadoExterno">Variable externa que vamos a inyectarle el id del estado encontrado</param>
    /// <returns>Verdadero si encuentra coincidencia en el nombreBuscado, falso de lo contrario</returns>
    public static bool TryObtenerId(string? nombreEstadoBuscado, out int idEstadoExterno)
    {
        nombreEstadoBuscado = nombreEstadoBuscado?.Trim();
        foreach (var (idEstado, nombreEstado) in Todos)
        {
            if (string.Equals(nombreEstado, nombreEstadoBuscado, StringComparison.OrdinalIgnoreCase))
            {
                idEstadoExterno = idEstado;
                return true;
            }
        }

        idEstadoExterno = 0;
        return false;
    }
}
