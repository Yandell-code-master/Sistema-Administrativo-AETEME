using System.Security.Cryptography;

namespace API.Util;

/// <summary>
/// Usar el algoritmo PBKDF2 para verificar la contraseña del usuario es la forma segura ya que al ser un algortimo lento evita ataques de fuerza bruta, tambien el
/// algoritmo siempre dura lo mismo en la comparacion por lo que evitamos dar informacion a posibles atacantes.
/// </summary>
public static class PasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;


    /// <summary>
    /// Hashea la contraseña
    /// </summary>
    /// <returs>Una tupla con dos datos: el array de bytes con la contraseña hasheada y un array con la salt</returs>
    public static (byte[] Hash, byte[] Salt) Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, HashSize);
        return (hash, salt);
    }


    /// <summary>
    /// Verifica la clave proporcionada contra el hash y el salt almacenados.
    /// </summary>
    /// <param name="password">La clave que deseamos verificar</param>
    /// <param name="hash">El hash de la contraseña</param>
    /// <param name="salt">El salt utilizado para generar el hash</param>
    /// <returns>Verdadero si la contraseña es correcta, falso de lo contrario</returns>
    public static bool Verify(string password, byte[] hash, byte[] salt)
    {
        var candidate = Rfc2898DeriveBytes.Pbkdf2(
            password, salt, Iterations, HashAlgorithmName.SHA256, hash.Length);
        return CryptographicOperations.FixedTimeEquals(candidate, hash);
    }
}
