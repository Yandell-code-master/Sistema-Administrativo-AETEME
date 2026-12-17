using API.Util;

namespace API.Interfaces;

/// <summary>
/// Envío de correos. Permite cambiar la implementación, por ejemplo en las pruebas.
/// </summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
