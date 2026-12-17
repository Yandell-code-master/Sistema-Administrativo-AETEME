using API.Data;
using API.Dtos;
using API.Interfaces;
using API.Models;
using API.Services;
using API.Util;
using API.Options;
using API.TipoRespuestas.RespuestasUsuarios;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace API.Tests.Services;

public class RegistroServiceTests
{
    [Fact]
    public async Task RegistrarAdministradorAsync_CreaUsuarioPendienteYEnviaCorreo()
    {
        await using var db = CrearDb();
        var email = new FakeEmailSender();
        var service = CrearServicio(db, email);

        var resultado = await service.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Ana Pérez",
                Correo = "ANA@EJEMPLO.COM",
                Contrasena = "Admin123!"
            },
            idUsuarioActor: 99);

        Assert.True(resultado.Ok);
        Assert.Equal(201, resultado.StatusCode);
        Assert.NotNull(resultado.Datos);
        Assert.Equal("ana@ejemplo.com", resultado.Datos!.Correo);
        Assert.False(resultado.Datos.CorreoVerificado);
        Assert.Equal("Pendiente", resultado.Datos.Estado);
        Assert.True(resultado.Datos.CorreoEnviado);

        var usuario = await db.Usuarios.SingleAsync();
        Assert.Equal(RolUsuario.Administrador, usuario.Rol);
        Assert.False(usuario.CorreoVerificado);
        Assert.True(usuario.Activo);
        Assert.NotEmpty(usuario.ContrasenaHash);
        Assert.NotEmpty(usuario.ContrasenaSalt);

        var token = await db.TokensVerificacionCorreo.SingleAsync();
        Assert.Equal(usuario.IdUsuario, token.IdUsuario);
        Assert.Null(token.FechaUso);
        Assert.True(token.FechaExpiracion > DateTime.UtcNow);

        var auditoria = await db.RegistrosAuditoria.SingleAsync();
        Assert.Equal(99, auditoria.IdUsuario);
        Assert.Equal("Usuarios", auditoria.Modulo);

        Assert.Single(email.Mensajes);
        Assert.Contains("/verificar?token=", email.Mensajes[0].HtmlBody);
    }

    [Fact]
    public async Task RegistrarAdministradorAsync_CorreoDuplicado_DevuelveConflicto()
    {
        await using var db = CrearDb();
        db.Usuarios.Add(CrearUsuario(correo: "admin@ejemplo.com", verificado: true));
        await db.SaveChangesAsync();

        var service = CrearServicio(db, new FakeEmailSender());
        var resultado = await service.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Otra Persona",
                Correo = "admin@ejemplo.com",
                Contrasena = "Admin123!"
            },
            idUsuarioActor: 1);

        Assert.False(resultado.Ok);
        Assert.Equal(409, resultado.StatusCode);
        Assert.Equal(1, await db.Usuarios.CountAsync());
    }

    [Fact]
    public async Task RegistrarAdministradorAsync_ContrasenaInvalida_DevuelveBadRequest()
    {
        await using var db = CrearDb();
        var service = CrearServicio(db, new FakeEmailSender());

        var resultado = await service.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Ana Pérez",
                Correo = "ana@ejemplo.com",
                Contrasena = "12345678"
            },
            idUsuarioActor: 1);

        Assert.False(resultado.Ok);
        Assert.Equal(400, resultado.StatusCode);
        Assert.Empty(db.Usuarios);
    }

    [Fact]
    public async Task VerificarCorreoAsync_TokenValido_MarcaCorreoComoVerificado()
    {
        await using var db = CrearDb();
        var email = new FakeEmailSender();
        var service = CrearServicio(db, email);

        await service.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Ana Pérez",
                Correo = "ana@ejemplo.com",
                Contrasena = "Admin123!"
            },
            idUsuarioActor: 1);

        var tokenPlano = ExtraerToken(email.Mensajes.Single().HtmlBody);
        var resultado = await service.VerificarCorreoAsync(tokenPlano);

        Assert.True(resultado.Ok);
        var usuario = await db.Usuarios.SingleAsync();
        Assert.True(usuario.CorreoVerificado);

        var token = await db.TokensVerificacionCorreo.SingleAsync();
        Assert.NotNull(token.FechaUso);
    }

    [Fact]
    public async Task VerificarCorreoAsync_TokenUsado_DevuelveError()
    {
        await using var db = CrearDb();
        var email = new FakeEmailSender();
        var service = CrearServicio(db, email);
        await service.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Ana Pérez",
                Correo = "ana@ejemplo.com",
                Contrasena = "Admin123!"
            },
            idUsuarioActor: 1);

        var tokenPlano = ExtraerToken(email.Mensajes.Single().HtmlBody);
        await service.VerificarCorreoAsync(tokenPlano);
        var segundoUso = await service.VerificarCorreoAsync(tokenPlano);

        Assert.False(segundoUso.Ok);
        Assert.Contains("ya fue utilizado", segundoUso.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task VerificarCorreoAsync_TokenVencido_DevuelveError()
    {
        await using var db = CrearDb();
        var service = CrearServicio(db, new FakeEmailSender());
        var usuario = CrearUsuario(correo: "ana@ejemplo.com", verificado: false);
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        var tokenPlano = "token-vencido";
        db.TokensVerificacionCorreo.Add(new TokenVerificacionCorreo
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = TokenService.Hash(tokenPlano),
            FechaExpiracion = DateTime.UtcNow.AddMinutes(-5)
        });
        await db.SaveChangesAsync();

        var resultado = await service.VerificarCorreoAsync(tokenPlano);

        Assert.False(resultado.Ok);
        Assert.Contains("venció", resultado.Mensaje, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ReenviarVerificacionAsync_InvalidaTokenAnteriorYGeneraUnoNuevo()
    {
        await using var db = CrearDb();
        var email = new FakeEmailSender();
        var service = CrearServicio(db, email);

        await service.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Ana Pérez",
                Correo = "ana@ejemplo.com",
                Contrasena = "Admin123!"
            },
            idUsuarioActor: 1);

        var tokenAnterior = ExtraerToken(email.Mensajes[0].HtmlBody);
        var resultado = await service.ReenviarVerificacionAsync("ana@ejemplo.com", idUsuarioActor: 1);

        Assert.True(resultado.Ok);
        Assert.Equal(202, resultado.StatusCode);
        Assert.Equal(2, email.Mensajes.Count);

        var tokenNuevo = ExtraerToken(email.Mensajes[1].HtmlBody);
        Assert.NotEqual(tokenAnterior, tokenNuevo);

        var anteriorInvalido = await service.VerificarCorreoAsync(tokenAnterior);
        Assert.False(anteriorInvalido.Ok);

        var nuevoValido = await service.VerificarCorreoAsync(tokenNuevo);
        Assert.True(nuevoValido.Ok);
    }

    private static RegistroService CrearServicio(AetemeDbContext db, FakeEmailSender email)
    {
        var opciones = Microsoft.Extensions.Options.Options.Create(new EmailOptions
        {
            Smtp = new SmtpOptions
            {
                Host = "localhost",
                Port = 1025,
                From = "no-reply@aeteme.local",
                FromName = "AETEME",
                Security = "None"
            },
            VerificacionUrlBase = "http://localhost:8000/verificar"
        });

        var tokenService = new TokenService(new ConfigurationManager(), db);
        return new RegistroService(db, email, opciones, NullLogger<RegistroService>.Instance, tokenService);
    }

    private static AetemeDbContext CrearDb()
    {
        var opciones = new DbContextOptionsBuilder<AetemeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AetemeDbContext(opciones);
    }

    private static Usuario CrearUsuario(string correo, bool verificado)
    {
        var (hash, salt) = PasswordHasher.Hash("Admin123!");
        return new Usuario
        {
            Rol = RolUsuario.Administrador,
            NombreCompleto = "Usuario Existente",
            Correo = correo,
            ContrasenaHash = hash,
            ContrasenaSalt = salt,
            CorreoVerificado = verificado,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };
    }

    private static string ExtraerToken(string html)
    {
        const string marcador = "token=";
        var inicio = html.IndexOf(marcador, StringComparison.Ordinal);
        Assert.True(inicio >= 0, "No se encontró token en el HTML.");
        inicio += marcador.Length;
        var fin = html.IndexOfAny(new[] { '"', '&', ' ', '\n', '\r', '<' }, inicio);
        var valor = fin >= 0 ? html[inicio..fin] : html[inicio..];
        return Uri.UnescapeDataString(valor);
    }

    private sealed class FakeEmailSender : IEmailSender
    {
        public List<EmailMessage> Mensajes { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Mensajes.Add(message);
            return Task.CompletedTask;
        }
    }
}
