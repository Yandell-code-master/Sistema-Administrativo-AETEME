using API.Services.Email;

namespace API.Tests.Services;

public class EmailMessageFactoryTests
{
    [Fact]
    public void CrearCorreoVerificacion_ConstruyeMensajeConDestinoYEnlace()
    {
        var mensaje = EmailMessageFactory.CrearCorreoVerificacion(
            correoDestino: "admin@ejemplo.com",
            nombreCompleto: "Ana Pérez",
            enlaceVerificacion: "http://localhost:8000/verificar?token=abc123");

        Assert.Equal("admin@ejemplo.com", mensaje.To);
        Assert.Equal("Verifique su cuenta de AETEME", mensaje.Subject);
        Assert.Contains("Ana Pérez", mensaje.PlainTextBody);
        Assert.Contains("http://localhost:8000/verificar?token=abc123", mensaje.PlainTextBody);
        Assert.Contains("Ana P&#233;rez", mensaje.HtmlBody);
        Assert.Contains("http://localhost:8000/verificar?token=abc123", mensaje.HtmlBody);
    }

    [Fact]
    public void CrearCorreoVerificacion_CodificaHtmlParaEvitarInyeccion()
    {
        var mensaje = EmailMessageFactory.CrearCorreoVerificacion(
            correoDestino: "admin@ejemplo.com",
            nombreCompleto: "<script>alerta</script>",
            enlaceVerificacion: "http://localhost:8000/verificar?token=a&b=<x>");

        Assert.DoesNotContain("<script>", mensaje.HtmlBody);
        Assert.Contains("&lt;script&gt;alerta&lt;/script&gt;", mensaje.HtmlBody);
        Assert.Contains("token=a&amp;b=&lt;x&gt;", mensaje.HtmlBody);
        Assert.Contains("<script>alerta</script>", mensaje.PlainTextBody);
    }
}
