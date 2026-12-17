namespace API.Util
{

    /// <summary>
    /// Utilidades compartidas.
    /// </summary>
    public class MetodosUtil
    {
        /// <summary>
        /// Normaliza un correo electrónico eliminando espacios y convirtiéndolo a minúsculas.
        /// </summary>
        /// <param name="correo">El correo electronico que se desea normalizar</param>
        /// <returns>El correo electrónico normalizado</returns>
        public static string NormalizarCorreo(string correo) => correo.Trim().ToLowerInvariant();
    }
}