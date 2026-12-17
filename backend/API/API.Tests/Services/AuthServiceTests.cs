using API.Data;
using API.Dtos;
using API.Models;
using API.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using API.enums;
using API.Util;
using API.Options;
using API.Interfaces;
using API.TipoRespuestas.RespuestasAutenticacion;

namespace API.Tests.Services;

public class AuthServiceTests
{
    [Fact]
    public async Task IniciarSesionAsync_CuentaPendiente_BloqueaLogin()
    {
        await using var db = CrearDb();
        var usuario = CrearUsuario("pendiente@ejemplo.com", verificado: false, contrasena: "Admin123!");
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        var auth = CrearAuthService(db);

        var resultado = await auth.IniciarSesionAsync(new LoginRequest
        {
            Correo = "PENDIENTE@EJEMPLO.COM",
            Contrasena = "Admin123!"
        });

        Assert.Equal(AuthResultadoTipo.CorreoNoVerificado, resultado.Tipo);
        Assert.Null(resultado.Datos);
    }

    [Fact]
    public async Task IniciarSesionAsync_CuentaVerificada_PermiteLogin()
    {
        await using var db = CrearDb();
        var usuario = CrearUsuario("admin@ejemplo.com", verificado: true, contrasena: "Admin123!");
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        var auth = CrearAuthService(db);

        var resultado = await auth.IniciarSesionAsync(new LoginRequest
        {
            Correo = "admin@ejemplo.com",
            Contrasena = "Admin123!"
        });

        Assert.Equal(AuthResultadoTipo.Exito, resultado.Tipo);
        Assert.NotNull(resultado.Datos);
        Assert.Equal("admin@ejemplo.com", resultado.Datos!.usuario.Correo);
    }

    [Fact]
    public async Task IniciarSesionAsync_ContrasenaIncorrecta_DevuelveCredencialesInvalidas()
    {
        await using var db = CrearDb();
        var usuario = CrearUsuario("admin@ejemplo.com", verificado: true, contrasena: "Admin123!");
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();

        var auth = CrearAuthService(db);

        var resultado = await auth.IniciarSesionAsync(new LoginRequest
        {
            Correo = "admin@ejemplo.com",
            Contrasena = "MalaClave1!"
        });

        Assert.Equal(AuthResultadoTipo.CredencialesInvalidas, resultado.Tipo);
    }

    [Fact]
    public async Task IniciarSesionAsync_DespuesDeVerificar_PermiteLogin()
    {
        await using var db = CrearDb();
        var email = new FakeEmailSender();
        var registro = CrearRegistroService(db, email);
        var auth = CrearAuthService(db);

        await registro.RegistrarAdministradorAsync(
            new RegistrarAdministradorRequest
            {
                NombreCompleto = "Ana Pérez",
                Correo = "ana@ejemplo.com",
                Contrasena = "Admin123!"
            },
            idUsuarioActor: 1);

        var bloqueado = await auth.IniciarSesionAsync(new LoginRequest
        {
            Correo = "ana@ejemplo.com",
            Contrasena = "Admin123!"
        });
        Assert.Equal(AuthResultadoTipo.CorreoNoVerificado, bloqueado.Tipo);

        var token = ExtraerToken(email.Mensajes.Single().HtmlBody);
        var verificacion = await registro.VerificarCorreoAsync(token);
        Assert.True(verificacion.Ok);

        var login = await auth.IniciarSesionAsync(new LoginRequest
        {
            Correo = "ana@ejemplo.com",
            Contrasena = "Admin123!"
        });
        Assert.Equal(AuthResultadoTipo.Exito, login.Tipo);
    }

    private static AuthService CrearAuthService(AetemeDbContext db)
    {
        var config = new ConfigurationManager();
        config["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["Jwt:Issuer"] = "AETEME";
        config["Jwt:Audience"] = "AETEME-Web";

        return new AuthService(db, new TokenService(config, db), CrearRegistroService(db, new FakeEmailSender()));
    }

    private static RegistroService CrearRegistroService(AetemeDbContext db, FakeEmailSender email)
    {
        var opciones = Microsoft.Extensions.Options.Options.Create(new EmailOptions
        {
            Smtp = new SmtpOptions { Host = "localhost", Port = 1025, From = "no-reply@aeteme.local", FromName = "AETEME", Security = "None" },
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

    private static Usuario CrearUsuario(string correo, bool verificado, string contrasena)
    {
        var (hash, salt) = PasswordHasher.Hash(contrasena);
        return new Usuario
        {
            Rol = RolUsuario.Administrador,
            NombreCompleto = "Usuario Prueba",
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
        Assert.True(inicio >= 0);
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
