using API.Data;
using API.Dtos;
using API.Models;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

/// <summary>
/// Login, renovación con rotación y cierre de sesión. Las cookie de refresh se gestionan
/// en el controller; aquí solo se persisten hashes y se aplican las reglas de negocio.
/// </summary>
public sealed record AuthResult(AuthResponse Response, string AccessToken, string RefreshToken);

public enum AuthResultadoTipo
{
    Exito,
    CredencialesInvalidas,
    CorreoNoVerificado
}

public sealed record AuthResultado(AuthResultadoTipo Tipo, AuthResult? Datos = null)
{
    public static AuthResultado Exito(AuthResult datos) => new(AuthResultadoTipo.Exito, datos);
    public static AuthResultado CredencialesInvalidas() => new(AuthResultadoTipo.CredencialesInvalidas);
    public static AuthResultado CorreoNoVerificado() => new(AuthResultadoTipo.CorreoNoVerificado);
}

public sealed class AuthService(AetemeDbContext db, TokenService tokenService)
{
    public async Task<AuthResultado> IniciarSesionAsync(
        LoginRequest request, CancellationToken cancellationToken = default)
    {
        var correo = RegistroService.NormalizarCorreo(request.Correo);
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.Correo == correo && u.Activo, cancellationToken);

        if (usuario is null ||
            !PasswordHasher.Verify(request.Contrasena, usuario.ContrasenaHash, usuario.ContrasenaSalt))
        {
            return AuthResultado.CredencialesInvalidas();
        }

        if (!usuario.CorreoVerificado)
        {
            return AuthResultado.CorreoNoVerificado();
        }

        var (refreshToken, hash, expiracion) = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = hash,
            FechaExpiracion = expiracion
        });
        await db.SaveChangesAsync(cancellationToken);

        var accessToken = tokenService.GenerateAccessToken(usuario);
        return AuthResultado.Exito(new AuthResult(BuildResponse(usuario), accessToken, refreshToken));
    }

    /// <summary>
    /// Renueva la sesión. Devuelve null cuando el token no existe, está vencido o fue revocado.
    /// En ese último caso revoca todos los tokens activos del usuario (familia).
    /// </summary>
    public async Task<AuthResultado> RenovarAsync(
        string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = TokenService.Hash(refreshToken);
        var registro = await db.RefreshTokens
            .Include(t => t.Usuario)
            .SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (registro is null)
        {
            return AuthResultado.CredencialesInvalidas();
        }

        if (registro.Revocado || registro.FechaExpiracion <= DateTime.UtcNow)
        {
            await RevocarFamiliaAsync(registro.IdUsuario, cancellationToken);
            return AuthResultado.CredencialesInvalidas();
        }

        if (!registro.Usuario.Activo)
        {
            return AuthResultado.CredencialesInvalidas();
        }

        if (!registro.Usuario.CorreoVerificado)
        {
            return AuthResultado.CorreoNoVerificado();
        }

        // Rotación: el token usado se revoca y se emite uno nuevo con ventana sliding.
        registro.Revocado = true;
        var (nuevoToken, nuevoHash, expiracion) = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            IdUsuario = registro.IdUsuario,
            TokenHash = nuevoHash,
            FechaExpiracion = expiracion
        });

        await db.SaveChangesAsync(cancellationToken);

        var accessToken = tokenService.GenerateAccessToken(registro.Usuario);
        return AuthResultado.Exito(new AuthResult(BuildResponse(registro.Usuario), accessToken, nuevoToken));
    }

    public async Task CerrarSesionAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        var hash = TokenService.Hash(refreshToken);
        var registro = await db.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (registro is null || registro.Revocado)
        {
            return;
        }

        registro.Revocado = true;
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task RevocarFamiliaAsync(int idUsuario, CancellationToken cancellationToken)
    {
        var tokens = await db.RefreshTokens
            .Where(t => t.IdUsuario == idUsuario && !t.Revocado)
            .ToListAsync(cancellationToken);

        foreach (var token in tokens)
        {
            token.Revocado = true;
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public static UsuarioResponse ToUsuarioResponse(Usuario usuario) => new()
    {
        IdUsuario = usuario.IdUsuario,
        Rol = usuario.Rol.ToString(),
        NombreCompleto = usuario.NombreCompleto,
        Correo = usuario.Correo
    };

    public async Task<UsuarioResponse?> ObtenerUsuarioActualAsync(
        int idUsuario, CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);
        return usuario is null ? null : ToUsuarioResponse(usuario);
    }

    private static AuthResponse BuildResponse(Usuario usuario) => new()
    {
        ExpiresIn = (int)TokenService.AccessTokenLifetime.TotalSeconds,
        Usuario = ToUsuarioResponse(usuario)
    };
}
