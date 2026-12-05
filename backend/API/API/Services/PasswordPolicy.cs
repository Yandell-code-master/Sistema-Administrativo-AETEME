namespace API.Services;

public static class PasswordPolicy
{
    public const string MensajeError =
        "La contraseña debe tener al menos 8 caracteres e incluir una mayúscula, un número y un símbolo.";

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
