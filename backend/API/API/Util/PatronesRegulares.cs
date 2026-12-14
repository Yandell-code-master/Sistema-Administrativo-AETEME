using System.Text.RegularExpressions;

namespace API.Util
{
    /// <summary>
    /// Clase que contiene los patrones regulares necesarios para las comprobaciones.
    /// </summary>
    public class PatronesRegulares
    {

        /// <summary>
        /// Un patron regular para comprobar que el nombre del usuario sea correcto
        /// </summary>
        public static readonly Regex PATRON_NOMBRE_COMPLETO =
            new("^[A-Za-zÁÉÍÓÚÑÜa-záéíóúñü\\s.-]+$", RegexOptions.Compiled);

        /// <summary>
        /// Un patron regular para comprobar que el correo del usuario sea correcto
        /// </summary>
        public static readonly Regex PATRON_CORREO =
            new("^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\\.[A-Za-z]{2,}$", RegexOptions.Compiled);

        /// <summary>
        /// Patron regular para verificar el nombre de la imagenes.
        /// </summary>
        public static readonly Regex NombreValido = new(
            @"^[0-9a-f]{32}\.(png|jpg)\z", RegexOptions.Compiled | RegexOptions.CultureInvariant);

        /// <summary>
        /// El patron regular dice cualquier espacio en blanco el + signfica que puende haber varios caracteres de espacio juntos y coincidiria. Por lo que lo usamos
        /// para ver si en un texto hay espacios en blanco.
        /// </summary>
        /// <example>
        /// "Hola   como   vas"
        /// Este texto coincide por que tiene espacios en blanco
        /// </example>
        public static readonly Regex Espacios = new(@"\s+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    }
}
