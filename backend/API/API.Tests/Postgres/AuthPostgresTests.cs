using System.Security.Cryptography;
using API.Data;
using API.Dtos;
using API.enums;
using API.Interfaces;
using API.Models;
using API.Options;
using API.Services;
using API.Tests.Infraestructura;
using API.TipoRespuestas.RespuestasAutenticacion;
using API.Util;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace API.Tests.Postgres;

/// <summary>
/// Pruebas de autenticación contra PostgreSQL real. La base en memoria no detectó que una consulta
/// no se podía traducir a SQL (solo falla con el proveedor real), por eso estas pruebas existen.
/// </summary>
public sealed class AuthPostgresTests(PostgresFixture postgres) : IClassFixture<PostgresFixture>
{
    private const string Contrasena = "Admin123!";

    [FactPostgres]
    public async Task IniciarSesion_CuentaVerificada_FuncionaEnPostgres()
    {
        var correo = CorreoUnico();
        await GuardarUsuarioAsync(correo, verificado: true);

        await using var db = postgres.CrearContexto();
        var resultado = await CrearAuthService(db).IniciarSesionAsync(
            new LoginRequest { Correo = correo, Contrasena = Contrasena });

        Assert.Equal(AuthResultadoTipo.Exito, resultado.Tipo);
        Assert.NotNull(resultado.Datos);
        Assert.Equal(correo, resultado.Datos!.usuario.Correo);
    }

    [FactPostgres]
    public async Task IniciarSesion_ContrasenaIncorrecta_DevuelveCredencialesInvalidas()
    {
        var correo = CorreoUnico();
        await GuardarUsuarioAsync(correo, verificado: true);

        await using var db = postgres.CrearContexto();
        var resultado = await CrearAuthService(db).IniciarSesionAsync(
            new LoginRequest { Correo = correo, Contrasena = "MalaClave1!" });

        Assert.Equal(AuthResultadoTipo.CredencialesInvalidas, resultado.Tipo);
    }

    [FactPostgres]
    public async Task IniciarSesion_CuentaSinVerificar_BloqueaElIngreso()
    {
        var correo = CorreoUnico();
        await GuardarUsuarioAsync(correo, verificado: false);

        await using var db = postgres.CrearContexto();
        var resultado = await CrearAuthService(db).IniciarSesionAsync(
            new LoginRequest { Correo = correo, Contrasena = Contrasena });

        Assert.Equal(AuthResultadoTipo.CorreoNoVerificado, resultado.Tipo);
    }

    [FactPostgres]
    public async Task Renovar_RotaElRefreshToken_YElAnteriorQuedaRevocado()
    {
        var correo = CorreoUnico();
        await GuardarUsuarioAsync(correo, verificado: true);

        string tokenOriginal;
        await using (var dbLogin = postgres.CrearContexto())
        {
            var login = await CrearAuthService(dbLogin).IniciarSesionAsync(
                new LoginRequest { Correo = correo, Contrasena = Contrasena });
            tokenOriginal = login.Datos!.RefreshToken;
        }

        await using (var dbRenovar = postgres.CrearContexto())
        {
            var renovado = await CrearAuthService(dbRenovar).RenovarAsync(tokenOriginal);

            Assert.Equal(AuthResultadoTipo.Exito, renovado.Tipo);
            Assert.NotEqual(tokenOriginal, renovado.Datos!.RefreshToken);
        }

        // El token usado ya no sirve: reutilizarlo debe rechazarse.
        await using var dbReuso = postgres.CrearContexto();
        var reuso = await CrearAuthService(dbReuso).RenovarAsync(tokenOriginal);
        Assert.Equal(AuthResultadoTipo.CredencialesInvalidas, reuso.Tipo);
    }

    [FactPostgres]
    public async Task CerrarSesion_RevocaElRefreshToken()
    {
        var correo = CorreoUnico();
        await GuardarUsuarioAsync(correo, verificado: true);

        string refreshToken;
        await using (var dbLogin = postgres.CrearContexto())
        {
            var login = await CrearAuthService(dbLogin).IniciarSesionAsync(
                new LoginRequest { Correo = correo, Contrasena = Contrasena });
            refreshToken = login.Datos!.RefreshToken;
        }

        await using (var dbCierre = postgres.CrearContexto())
        {
            await CrearAuthService(dbCierre).CerrarSesionAsync(refreshToken);
        }

        await using var dbRenovar = postgres.CrearContexto();
        var renovado = await CrearAuthService(dbRenovar).RenovarAsync(refreshToken);
        Assert.Equal(AuthResultadoTipo.CredencialesInvalidas, renovado.Tipo);
    }

    private async Task GuardarUsuarioAsync(string correo, bool verificado)
    {
        var (hash, salt) = PasswordHasher.Hash(Contrasena);
        await using var db = postgres.CrearContexto();
        db.Usuarios.Add(new Usuario
        {
            Rol = RolUsuario.Administrador,
            NombreCompleto = "Usuario Prueba",
            Correo = correo,
            ContrasenaHash = hash,
            ContrasenaSalt = salt,
            CorreoVerificado = verificado,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }

    // Cada prueba usa su propio correo porque todas comparten la misma base temporal.
    private static string CorreoUnico() => $"{Guid.NewGuid():N}@ejemplo.com";

    private static AuthService CrearAuthService(AetemeDbContext db)
    {
        var config = new ConfigurationManager();
        config["Jwt:Key"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        config["Jwt:Issuer"] = "AETEME";
        config["Jwt:Audience"] = "AETEME-Web";

        var tokenService = new TokenService(config, db);
        var opciones = Microsoft.Extensions.Options.Options.Create(new EmailOptions
        {
            Smtp = new SmtpOptions { Host = "localhost", Port = 1025, From = "no-reply@aeteme.local", FromName = "AETEME", Security = "None" },
            VerificacionUrlBase = "http://localhost:8000/verificar"
        });
        var registro = new RegistroService(
            db, new EmailSenderNulo(), opciones, NullLogger<RegistroService>.Instance, tokenService);

        return new AuthService(db, tokenService, registro);
    }

    private sealed class EmailSenderNulo : IEmailSender
    {
        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
