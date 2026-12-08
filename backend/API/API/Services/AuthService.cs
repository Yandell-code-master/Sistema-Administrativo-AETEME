using System.Text.RegularExpressions;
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

public sealed class AuthService(
    AetemeDbContext db,
    TokenService tokenService,
    RegistroService registroService)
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

    public static PerfilResponse ToPerfilResponse(Usuario usuario) => new()
    {
        IdUsuario = usuario.IdUsuario,
        Rol = usuario.Rol.ToString(),
        NombreCompleto = usuario.NombreCompleto,
        Correo = usuario.Correo,
        CorreoVerificado = usuario.CorreoVerificado,
        FechaCreacion = usuario.FechaCreacion
    };

    /// <summary>
    /// Cuenta actual del usuario autenticado para la pantalla de Mi Perfil
    /// (RF-SU-01.02.03 y RF-SU-01.02.04).
    /// </summary>
    public async Task<PerfilResponse?> ObtenerPerfilAsync(
        int idUsuario, CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);
        return usuario is null ? null : ToPerfilResponse(usuario);
    }

    /// <summary>
    /// Actualización de los datos de la propia cuenta (RF-SU-01.02.03): nombre y correo de
    /// inicio de sesión. Requiere la contraseña actual. Al cambiar el correo se exige volver a
    /// verificarlo (CorreoVerificado = false) y se envía el enlace al nuevo correo; la sesión
    /// actual NO se revoca, por lo que no se cierra ninguna.
    /// </summary>
    public async Task<OperacionResultado> ActualizarPerfilAsync(
        int idUsuario,
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);

        if (usuario is null)
        {
            return OperacionResultado.NoEncontrado("No existe una cuenta activa con ese identificador.");
        }

        if (!PasswordHasher.Verify(request.ContrasenaActual, usuario.ContrasenaHash, usuario.ContrasenaSalt))
        {
            return OperacionResultado.Invalido("La contraseña actual es incorrecta.");
        }

        var nombre = request.NombreCompleto.Trim();
        if (nombre.Length < 3 || nombre.Length > 80)
        {
            return OperacionResultado.Invalido("El nombre debe tener entre 3 y 80 caracteres.");
        }

        if (!PATRON_NOMBRE_COMPLETO.IsMatch(nombre))
        {
            return OperacionResultado.Invalido("Solo se admiten letras, tildes, espacios, puntos y guiones.");
        }

        var correo = RegistroService.NormalizarCorreo(request.Correo);
        if (string.IsNullOrWhiteSpace(correo) || !PATRON_CORREO.IsMatch(correo))
        {
            return OperacionResultado.Invalido("Ingrese una dirección de correo válida.");
        }

        var correoEnUso = await db.Usuarios
            .AnyAsync(u => u.Correo == correo && u.IdUsuario != idUsuario, cancellationToken);
        if (correoEnUso)
        {
            return OperacionResultado.Conflicto("Ya existe una cuenta registrada con ese correo.");
        }

        var correoAnterior = usuario.Correo;
        usuario.NombreCompleto = nombre;
        usuario.Correo = correo;
        var correoCambiado = !string.Equals(correoAnterior, correo, StringComparison.Ordinal);
        if (correoCambiado)
        {
            usuario.CorreoVerificado = false;
        }

        await db.SaveChangesAsync(cancellationToken);

        if (correoCambiado)
        {
            await registroService.EmitirYEnviarVerificacionAsync(usuario, cancellationToken);
        }

        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuario,
            Modulo = "Usuarios",
            Accion = $"Modificación de perfil: {correo}",
            Fecha = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        return OperacionResultado.Exito(
            correoCambiado
                ? "Perfil actualizado. Se envió un correo de verificación al nuevo correo."
                : "Perfil actualizado correctamente.");
    }

    /// <summary>
    /// Cambio de la contraseña de la propia cuenta (RF-SU-01.02.03). Requiere la contraseña
    /// actual, valida la política de contraseñas y revoca los refresh tokens de las demás
    /// sesiones, conservando la actual.
    /// </summary>
    public async Task<OperacionResultado> CambiarContrasenaAsync(
        int idUsuario,
        CambiarContrasenaRequest request,
        string? refreshTokenActual,
        CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);

        if (usuario is null)
        {
            return OperacionResultado.NoEncontrado("No existe una cuenta activa con ese identificador.");
        }

        if (!PasswordHasher.Verify(request.ContrasenaActual, usuario.ContrasenaHash, usuario.ContrasenaSalt))
        {
            return OperacionResultado.Invalido("La contraseña actual es incorrecta.");
        }

        if (string.Equals(request.NuevaContrasena, request.ContrasenaActual, StringComparison.Ordinal))
        {
            return OperacionResultado.Invalido("La nueva contraseña debe ser distinta de la actual.");
        }

        if (!PasswordPolicy.EsValida(request.NuevaContrasena))
        {
            return OperacionResultado.Invalido(PasswordPolicy.MensajeError);
        }

        var (hash, salt) = PasswordHasher.Hash(request.NuevaContrasena);
        usuario.ContrasenaHash = hash;
        usuario.ContrasenaSalt = salt;

        if (string.IsNullOrEmpty(refreshTokenActual))
        {
            return OperacionResultado.Invalido("No hay sesión activa.");
        }

        var tokenHashActual = TokenService.Hash(refreshTokenActual);
        var sesionesActivas = await db.RefreshTokens
            .Where(t => t.IdUsuario == idUsuario && !t.Revocado && t.TokenHash != tokenHashActual)
            .ToListAsync(cancellationToken);
        foreach (var sesion in sesionesActivas)
        {
            sesion.Revocado = true;
        }

        await db.SaveChangesAsync(cancellationToken);

        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuario,
            Modulo = "Usuarios",
            Accion = $"Cambio de contraseña del usuario: {usuario.Correo}",
            Fecha = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        return OperacionResultado.Exito("Contraseña actualizada correctamente.");
    }

    /// <summary>
    /// Baja lógica de la propia cuenta desde Mi Perfil (RF-SU-01.02.04). Requiere la contraseña
    /// actual y no aplica a la cuenta SuperAdministrador, que no puede darse de baja desde la
    /// propia interfaz.
    /// </summary>
    public async Task<OperacionResultado> DarDeBajaPropiaAsync(
        int idUsuario,
        DarDeBajaRequest request,
        CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);

        if (usuario is null)
        {
            return OperacionResultado.NoEncontrado("No existe una cuenta activa con ese identificador.");
        }

        if (!PasswordHasher.Verify(request.Contrasena, usuario.ContrasenaHash, usuario.ContrasenaSalt))
        {
            return OperacionResultado.Invalido("La contraseña es incorrecta.");
        }

        if (usuario.Rol == RolUsuario.SuperAdministrador)
        {
            return OperacionResultado.Conflicto(
                "El SuperAdministrador no puede dar de baja su propia cuenta.");
        }

        usuario.Activo = false;

        var tokensActivos = await db.RefreshTokens
            .Where(t => t.IdUsuario == idUsuario && !t.Revocado)
            .ToListAsync(cancellationToken);
        foreach (var token in tokensActivos)
        {
            token.Revocado = true;
        }

        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuario,
            Modulo = "Usuarios",
            Accion = $"Baja lógica de la propia cuenta: {usuario.Correo}",
            Fecha = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        return OperacionResultado.Eliminado("Cuenta dada de baja correctamente.");
    }

    private static readonly Regex PATRON_NOMBRE_COMPLETO =
        new("^[A-Za-zÁÉÍÓÚÑÜa-záéíóúñü\\s.-]+$", RegexOptions.Compiled);

    private static readonly Regex PATRON_CORREO =
        new("^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\\.[A-Za-z]{2,}$", RegexOptions.Compiled);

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
