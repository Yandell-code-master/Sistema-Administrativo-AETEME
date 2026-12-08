namespace API.Services.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public SmtpOptions Smtp { get; init; } = new();
    public string VerificacionUrlBase { get; init; } = string.Empty;

    public void EnsureValid(bool isProduction)
    {
        if (!isProduction)
        {
            return;
        }

        var faltantes = new List<string>();
        if (string.IsNullOrWhiteSpace(Smtp.Host)) faltantes.Add("Email:Smtp:Host");
        if (Smtp.Port <= 0) faltantes.Add("Email:Smtp:Port");
        if (string.IsNullOrWhiteSpace(Smtp.From)) faltantes.Add("Email:Smtp:From");
        if (string.IsNullOrWhiteSpace(VerificacionUrlBase)) faltantes.Add("Email:VerificacionUrlBase");

        if (faltantes.Count > 0)
        {
            throw new InvalidOperationException(
                "Falta configuración de correo en producción: " + string.Join(", ", faltantes));
        }
    }
}

public sealed class SmtpOptions
{
    public string Host { get; init; } = string.Empty;
    public int Port { get; init; } = 1025;
    public string? User { get; init; }
    public string? Password { get; init; }
    public string From { get; init; } = string.Empty;
    public string FromName { get; init; } = "AETEME";
    public string Security { get; init; } = "None";
}
