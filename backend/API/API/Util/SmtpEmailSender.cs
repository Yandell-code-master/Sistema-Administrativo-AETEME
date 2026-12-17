using API.Interfaces;
using API.Options;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace API.Util;

/// <summary>
/// Envía correos por SMTP con la configuración de la sección Email.
/// </summary>
public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    /// <summary>
    /// Envía un mensaje. Lanza InvalidOperationException si no hay servidor SMTP configurado.
    /// </summary>
    /// <param name="message">Destinatario, asunto y contenido</param>
    /// <param name="cancellationToken">Permite cancelar la operación si la petición se aborta</param>
    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        var config = options.Value;
        if (string.IsNullOrWhiteSpace(config.Smtp.Host))
        {
            throw new InvalidOperationException("No se configuró Email:Smtp:Host.");
        }

        var mime = new MimeMessage();
        mime.From.Add(new MailboxAddress(config.Smtp.FromName, config.Smtp.From));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new BodyBuilder
        {
            TextBody = message.PlainTextBody,
            HtmlBody = message.HtmlBody
        }.ToMessageBody();

        using var client = new SmtpClient();
        var secureSocket = ParseSecurity(config.Smtp.Security);

        await client.ConnectAsync(config.Smtp.Host, config.Smtp.Port, secureSocket, cancellationToken);

        if (!string.IsNullOrWhiteSpace(config.Smtp.User))
        {
            await client.AuthenticateAsync(config.Smtp.User, config.Smtp.Password ?? string.Empty, cancellationToken);
        }

        await client.SendAsync(new SendRequest(mime), cancellationToken);
        await client.DisconnectAsync(quit: true, cancellationToken);

        logger.LogInformation("Correo enviado a {CorreoDestino} con asunto {Asunto}.", message.To, message.Subject);
    }

    /// <summary>
    /// Traduce el texto de Email:Smtp:Security a la opción de cifrado de MailKit.
    /// </summary>
    private static SecureSocketOptions ParseSecurity(string? security)
    {
        return security?.Trim().ToLowerInvariant() switch
        {
            "starttls" => SecureSocketOptions.StartTls,
            "starttlswhenavailable" => SecureSocketOptions.StartTlsWhenAvailable,
            "sslonconnect" or "ssl" or "tls" => SecureSocketOptions.SslOnConnect,
            "none" or "" or null => SecureSocketOptions.None,
            "auto" => SecureSocketOptions.Auto,
            _ => SecureSocketOptions.Auto
        };
    }
}
