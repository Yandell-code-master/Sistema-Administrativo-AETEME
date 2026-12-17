using API.Util;
using System.Runtime.CompilerServices;

namespace API.Models;

/// <summary>
/// Noticia de la asociación. Se elimina de forma lógica con Activo = false.
/// </summary>
public sealed class Noticia
{
    private const int ExtractoMax = 120;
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

    /// <summary>
    /// Nos da un extracto del texto de cuerpo basandose en un numero maximo constante
    /// </summary>
    /// <returns>El texto extraido del cuerpo</returns>
    public string ObtenerExtractoDelCuerpo()
    {
        // Aqui le decimos que en las partes del texto que coincidan con el patron regular reemplace por espacios " "
        var cuerpoSinEspaciosDemas = PatronesRegulares.Espacios.Replace(Cuerpo, " ").Trim();

        // Si el cuerpo sobrepasa lo maximo que podemos mostrar en la pagina entonces solamente devuelve un extracto del mismo
        return cuerpoSinEspaciosDemas.Length > ExtractoMax ? $"{cuerpoSinEspaciosDemas[..ExtractoMax].TrimEnd()}…" : cuerpoSinEspaciosDemas;
    }
}
