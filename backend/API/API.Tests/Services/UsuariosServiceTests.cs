using API.Data;
using API.Dtos;
using API.Interfaces;
using API.Models;
using API.Options;
using API.Services;
using API.Util;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace API.Tests.Services;

public class UsuariosServiceTests
{
    private const string Contrasena = "Admin123!";

    [Fact]
    public async Task ActualizarPerfilAsync_SoloCambiaElNombre_ConservaLaVerificacion()
    {
        await using var db = CrearDb();
        var usuario = await AgregarUsuarioAsync(db);
        var email = new FakeEmailSender();

        var resultado = await CrearServicio(db, email).ActualizarPerfilAsync(
            usuario.IdUsuario, Solicitud("Nombre Nuevo", "admin@ejemplo.com"));

        Assert.True(resultado.Ok);
        Assert.True(usuario.CorreoVerificado);
        Assert.Equal(0, email.Enviados);
    }

    [Fact]
    public async Task ActualizarPerfilAsync_CambiaElCorreo_PideVerificarDeNuevo()
    {
        await using var db = CrearDb();
        var usuario = await AgregarUsuarioAsync(db);
        var email = new FakeEmailSender();

        var resultado = await CrearServicio(db, email).ActualizarPerfilAsync(
            usuario.IdUsuario, Solicitud("Usuario Prueba", "nuevo@ejemplo.com"));

        Assert.True(resultado.Ok);
        Assert.False(usuario.CorreoVerificado);
        Assert.Equal(1, email.Enviados);
    }

    private static ActualizarPerfilRequest Solicitud(string nombre, string correo) => new()
    {
        NombreCompleto = nombre,
        Correo = correo,
        ContrasenaActual = Contrasena
    };

    private static async Task<Usuario> AgregarUsuarioAsync(AetemeDbContext db)
    {
        var (hash, salt) = PasswordHasher.Hash(Contrasena);
        var usuario = new Usuario
        {
            Rol = RolUsuario.Administrador,
            NombreCompleto = "Usuario Prueba",
            Correo = "admin@ejemplo.com",
            ContrasenaHash = hash,
            ContrasenaSalt = salt,
            CorreoVerificado = true,
            Activo = true,
            FechaCreacion = DateTime.UtcNow
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        return usuario;
    }

    private static UsuariosService CrearServicio(AetemeDbContext db, FakeEmailSender email)
    {
        var opciones = Microsoft.Extensions.Options.Options.Create(new EmailOptions
        {
            VerificacionUrlBase = "http://localhost:8000/verificar"
        });
        var tokenService = new TokenService(new ConfigurationManager(), db);
        var registro = new RegistroService(db, email, opciones, NullLogger<RegistroService>.Instance, tokenService);
        return new UsuariosService(db, registro, tokenService);
    }

    private static AetemeDbContext CrearDb() => new(
        new DbContextOptionsBuilder<AetemeDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private sealed class FakeEmailSender : IEmailSender
    {
        public int Enviados { get; private set; }

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Enviados++;
            return Task.CompletedTask;
        }
    }
}
