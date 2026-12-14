using API.Util;
using API.Options;

namespace API.Tests.Services;

public class EmailOptionsTests
{
    [Fact]
    public void EnsureValid_EnDesarrollo_NoExigeConfiguracion()
    {
        var options = new EmailOptions();

        var ex = Record.Exception(() => options.EnsureValid(isProduction: false));

        Assert.Null(ex);
    }

    [Fact]
    public void EnsureValid_EnProduccion_ExigeConfiguracionMinima()
    {
        var options = new EmailOptions();

        var ex = Assert.Throws<InvalidOperationException>(() => options.EnsureValid(isProduction: true));

        Assert.Contains("Email:Smtp:Host", ex.Message);
        Assert.Contains("Email:Smtp:From", ex.Message);
        Assert.Contains("Email:VerificacionUrlBase", ex.Message);
    }

    [Fact]
    public void EnsureValid_EnProduccion_AceptaConfiguracionCompleta()
    {
        var options = new EmailOptions
        {
            Smtp = new SmtpOptions
            {
                Host = "smtp.ejemplo.com",
                Port = 587,
                From = "no-reply@aeteme.local",
                FromName = "AETEME",
                Security = "StartTls"
            },
            VerificacionUrlBase = "https://aeteme.ejemplo.com/verificar"
        };

        var ex = Record.Exception(() => options.EnsureValid(isProduction: true));

        Assert.Null(ex);
    }
}
