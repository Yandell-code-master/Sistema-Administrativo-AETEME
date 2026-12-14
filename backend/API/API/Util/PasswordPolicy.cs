namespace API.Util;

/// <summary>
/// Clase encargada de verificar que la contraseñas de los usuarios cumplan con la politica de seguridad.
/// </summary>
public static class PasswordPolicy
{
    /// <summary>
    /// Comprueba que la contraseña ingresada cumpla con las politica de seguidad adecuadas que son las siguientes:
    /// 1. Minimo 8 caracteres
    /// 2. Debe tener almenos una mayuscula
    /// 3. Debe tener un numero.
    /// 4. Debe tener un simbolo especial
    /// </summary>
    /// <param name="password">La contraseña que se desea verificar</param>
    /// <returns>Verdadero si la contraseña es valida, falso de lo contrario</returns>
    public static bool EsValida(string? password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            return false;
        }

        var tieneMayuscula = password.Any(char.IsUpper);
        var tieneNumero = password.Any(char.IsDigit);
        var tieneSimbolo = password.Any(c => !char.IsLetterOrDigit(c));

        return tieneMayuscula && tieneNumero && tieneSimbolo;
    }
}
