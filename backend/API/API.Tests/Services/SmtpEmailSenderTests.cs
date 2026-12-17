using API.Util;
using API.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace API.Tests.Services;

public class SmtpEmailSenderTests
{
    [Fact]
    public async Task SendAsync_SinHost_LanzaErrorClaro()
    {
        var sender = new SmtpEmailSender(
            Microsoft.Extensions.Options.Options.Create(new EmailOptions()),
            NullLogger<SmtpEmailSender>.Instance);

        var mensaje = new EmailMessage("destino@ejemplo.com", "Asunto", "Texto", "<p>Html</p>");

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync(mensaje));

        Assert.Contains("Email:Smtp:Host", ex.Message);
    }
}
