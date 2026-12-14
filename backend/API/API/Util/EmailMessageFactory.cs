using System.Net;

namespace API.Util;

/// <summary>
/// Encargada de crear los mensajes de correo
/// </summary>
public static class EmailMessageFactory
{
    /// <summary>
    /// Manda un correo de verificacion al email del usuario
    /// </summary>
    /// <param name="correoDestino">Correo que se desea verificar</param>
    /// <param name="nombreCompleto">Nombre del usuario que se desea verificar</param>
    /// <param name="enlaceVerificacion">La URL del endpoint de verificacion</param>
    /// <returns>Objeto de EmailMessage con toda la informacion necesaria del email</returns>
    public static EmailMessage CrearCorreoVerificacion(
        string correoDestino,
        string nombreCompleto,
        string enlaceVerificacion)
    {
        var nombre = WebUtility.HtmlEncode(nombreCompleto);
        var enlace = WebUtility.HtmlEncode(enlaceVerificacion);

        var texto = $"""
            Hola {nombreCompleto},

            Se creó una cuenta administrativa para usted en AETEME.

            Para verificar su correo y activar la cuenta, abra este enlace:
            {enlaceVerificacion}

            Si usted no esperaba este correo, puede ignorarlo.
            """;

        var html = $"""
            <!doctype html>
            <html lang="es">
              <body style="font-family: Arial, sans-serif; line-height: 1.5; color: #1f2937;">
                <h2 style="margin-bottom: 8px;">Verifique su cuenta</h2>
                <p>Hola {nombre},</p>
                <p>Se creó una cuenta administrativa para usted en AETEME.</p>
                <p>Para verificar su correo y activar la cuenta, use el siguiente enlace:</p>
                <p>
                  <a href="{enlace}" style="display:inline-block;padding:10px 16px;background:#0f4c81;color:#ffffff;text-decoration:none;border-radius:6px;">
                    Verificar correo
                  </a>
                </p>
                <p style="font-size: 14px; color: #4b5563;">Si el botón no funciona, copie y pegue este enlace en su navegador:<br />
                  <a href="{enlace}">{enlace}</a>
                </p>
                <p style="font-size: 14px; color: #4b5563;">Si usted no esperaba este correo, puede ignorarlo.</p>
              </body>
            </html>
            """;

        return new EmailMessage(
            To: correoDestino,
            Subject: "Verifique su cuenta de AETEME",
            PlainTextBody: texto,
            HtmlBody: html);
    }
}
