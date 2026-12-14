using System.Security.Cryptography;

namespace API.Util
{
   
    public class MetodosUtil
    {
        private const int Iterations = 100_000;

        /// <summary>
        /// // Normaliza un correo electrónico eliminando espacios y convirtiéndolo a minúsculas.
        /// </summary>
        /// <param name="correo">El correo electronico que se desea normalizar</param>
        /// <returns>El correo electrónico normalizado</returns>
        public static string NormalizarCorreo(string correo) => correo.Trim().ToLowerInvariant();

        /// <summary>
        /// Compara dos hashes con un tiempo constante
        /// </summary>
        /// <param name="hashA">primer hash a comparar</param>
        /// <param name="hashB">segundo hash a comparar</param>
        /// <returns></returns>
        public static bool HashVerify(byte[] hashA, byte[] hashB)
            => CryptographicOperations.FixedTimeEquals(hashA, hashB);

    }

}