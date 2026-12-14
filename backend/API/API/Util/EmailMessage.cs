namespace API.Util;

/// <summary>
/// Clase que representa el Email que se la va a mandar al usuario para que verifique su correo
/// </summary>
/// <param name="To">Destinatario</param>
/// <param name="Subject">Asunto</param>
/// <param name="PlainTextBody">El texto</param>
/// <param name="HtmlBody">El HTML para agrear elementos al correo</param>
public sealed record EmailMessage(
    string To,
    string Subject,
    string PlainTextBody,
    string HtmlBody);
