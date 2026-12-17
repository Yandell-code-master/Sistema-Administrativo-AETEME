using System.Security.Cryptography;
using API.Data;
using API.Dtos;
using API.Models;
using API.Util;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using API.TipoRespuestas.RespuestasUsuarios;
using API.Interfaces;
using API.Options;

namespace API.Services;

/// <summary>
/// Clase que contiene toda la logica para realizar el registro de los usuarios.
/// </summary>
/// <param name="db">Contexto de la base de datos</param>
/// <param name="emailSender">Servicio de envio de correos electronicos</param>
/// <param name="emailOptions">Es el objeto que ASP.NET inyecta con todas la configuraciones para el servicio de Email que vienen de variables de entornos</param>
/// <param name="logger">Es un registrador de eventos</param>
/// <param name="tokenService">Servicio que me permite adminstrar tokens</param>
public sealed class RegistroService(
    AetemeDbContext db,
    IEmailSender emailSender,
    IOptions<EmailOptions> emailOptions,
    ILogger<RegistroService> logger,
    TokenService tokenService)
{
    /// <summary>
    /// Le permite al SuperAdministrador registrar un Usuario Administrador
    /// </summary>
    /// <param name="request">Toda la informacion necesaria para hacer un registro</param>
    /// <param name="idUsuarioActor">El ID del SuperAdministrador</param>
    /// <returns>Un objeto de RegistroResultado con los datos del Usuario mapeados a un RegistroUsuarioResponse</returns>
    public async Task<RegistroResultado> RegistrarAdministradorAsync(
        RegistrarAdministradorRequest request,
        int idUsuarioActor,
        CancellationToken cancellationToken = default)
    {
        var nombre = request.NombreCompleto.Trim();
        var correo = MetodosUtil.NormalizarCorreo(request.Correo);

        if (string.IsNullOrWhiteSpace(nombre))
        {
            return RegistroResultado.Validacion("El nombre completo es obligatorio.");
        }

        if (!PasswordPolicy.EsValida(request.Contrasena))
        {
            return RegistroResultado.Validacion("La contraseña debe tener al menos 8 caracteres e incluir una mayúscula, un número y un símbolo.");
        }

        var correoExiste = await db.Usuarios.AnyAsync(u => u.Correo == correo, cancellationToken);
        if (correoExiste)
        {
            return RegistroResultado.Conflicto("Ya existe una cuenta registrada con ese correo.");
        }

        var (hash, salt) = PasswordHasher.Hash(request.Contrasena);
        var usuario = new Usuario
        {
            Rol = RolUsuario.Administrador,
            NombreCompleto = nombre,
            Correo = correo,
            ContrasenaHash = hash,
            ContrasenaSalt = salt,
            CorreoVerificado = false,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };

        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync(cancellationToken);

        // Necesario el ID del SuperAdministrador para registrar en la auditoria
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuarioActor,
            Modulo = "Usuarios",
            Accion = $"Registro de administrador pendiente de verificación: {correo}",
            Fecha = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        var correoEnviado = await EmitirYEnviarVerificacionAsync(usuario, cancellationToken);

        return RegistroResultado.Exito(new RegistroUsuarioResponse
        {
            IdUsuario = usuario.IdUsuario,
            NombreCompleto = usuario.NombreCompleto,
            Correo = usuario.Correo,
            CorreoVerificado = usuario.CorreoVerificado,
            Estado = "Pendiente",
            CorreoEnviado = correoEnviado
        });
    }

    /// <summary>
    /// Reenvia el correo de verificion, solo en caso de que no este ya verificada
    /// </summary>
    /// <param name="correoRequest">Correo que deseamos verificar</param>
    /// <param name="idUsuarioActor">ID del usuario SuperAdministrador</param>
    /// <returns>Retorna un objeto OperacionResultado dependiendo de como se trato la peticion</returns>
    public async Task<OperacionResultado> ReenviarVerificacionAsync(
        string correoRequest,
        int idUsuarioActor,
        CancellationToken cancellationToken = default)
    {
        var correo = MetodosUtil.NormalizarCorreo(correoRequest);
        var usuario = await db.Usuarios.SingleOrDefaultAsync(
            u => u.Correo == correo && u.Activo,
            cancellationToken);

        if (usuario is null)
        {
            return OperacionResultado.NoEncontrado("No se encontró una cuenta activa con ese correo.");
        }

        if (usuario.CorreoVerificado)
        {
            return OperacionResultado.Conflicto("La cuenta ya está verificada.");
        }

        await tokenService.InvalidarTokensVerificacionCorreoActivosAsync(usuario.IdUsuario, cancellationToken);

        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuarioActor,
            Modulo = "Usuarios",
            Accion = $"Reenvío de verificación de correo: {correo}",
            Fecha = DateTime.UtcNow
        });

        var correoEnviado = await EmitirYEnviarVerificacionAsync(usuario, cancellationToken);
        if (!correoEnviado)
        {
            return new OperacionResultado(true, StatusCodes.Status202Accepted,
                "Se generó un nuevo enlace, pero no se pudo enviar el correo. Intente reenviar más tarde.");
        }

        return OperacionResultado.Aceptado("Se envió un nuevo enlace de verificación.");
    }
    /// <summary>
    /// Permite verificar el correo de un usuario
    /// </summary>
    /// <param name="tokenVerficacionCorreo">El token de verificacion</param>
    /// <returns>Objeto OpearcionRresultado con la informacion del resultado de la peticion</returns>
    public async Task<OperacionResultado> VerificarCorreoAsync(
        string tokenVerificacionCorreo,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(tokenVerificacionCorreo))
        {
            return OperacionResultado.Invalido("El token de verificación no es válido.");
        }

        byte[] tokenHash;
        try
        {
            tokenHash = TokenService.Hash(tokenVerificacionCorreo);
        }
        catch
        {
            return OperacionResultado.Invalido("El token de verificación no es válido.");
        }

        var registro = await db.TokensVerificacionCorreo
            .Include(t => t.Usuario) // El include es necesario por que por default EF core no hace los joins solo traeria los tokens con el usuario null
            .SingleOrDefaultAsync(t => t.TokenHash == tokenHash, cancellationToken);

        if (registro is null)
        {
            return OperacionResultado.Invalido("El enlace de verificación no es válido.");
        }

        if (registro.FechaUso is not null)
        {
            return OperacionResultado.Invalido("Este enlace de verificación ya fue utilizado.");
        }

        if (registro.FechaExpiracion <= DateTime.UtcNow)
        {
            return OperacionResultado.Invalido("El enlace de verificación venció. Solicite uno nuevo.");
        }

        if (!registro.Usuario.Activo)
        {
            return OperacionResultado.Invalido("La cuenta no está activa.");
        }

        registro.FechaUso = DateTime.UtcNow;
        registro.Usuario.CorreoVerificado = true;

        // Un solo uso: invalida cualquier otro token pendiente del usuario.
        var otrosTokens = await db.TokensVerificacionCorreo
            .Where(t => t.IdUsuario == registro.IdUsuario && t.FechaUso == null && t.IdTokenVerificacion != registro.IdTokenVerificacion)
            .ToListAsync(cancellationToken);
        foreach (var otro in otrosTokens)
        {
            otro.FechaUso = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return OperacionResultado.Exito("Correo verificado correctamente. Ya puede iniciar sesión.");
    }

    /// <summary>
    /// Hace el envio del correo de verificacion
    /// </summary>
    /// <param name="usuario">El usuario al que ser desea verificar</param>
    /// <returns>Verdadero si logra enviar el correo, falso de lo contrario</returns>
    public async Task<bool> EmitirYEnviarVerificacionAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        var (tokenVerificacionCorreoString, tokenVerificacionCorreoHash, expiracion) = TokenService.GenerarTokenVerificacionCorreo();
        db.TokensVerificacionCorreo.Add(new TokenVerificacionCorreo
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = tokenVerificacionCorreoHash,
            FechaExpiracion = expiracion
        });
        await db.SaveChangesAsync(cancellationToken);

        var baseUrl = emailOptions.Value.VerificacionUrlBase.TrimEnd('/');
        var enlace = $"{baseUrl}?token={Uri.EscapeDataString(tokenVerificacionCorreoString)}";
        var mensaje = EmailMessageFactory.CrearCorreoVerificacion(usuario.Correo, usuario.NombreCompleto, enlace);

        try
        {
            await emailSender.SendAsync(mensaje, cancellationToken);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "No se pudo enviar el correo de verificación a {Correo}.", usuario.Correo);
            return false;
        }
    }
}
