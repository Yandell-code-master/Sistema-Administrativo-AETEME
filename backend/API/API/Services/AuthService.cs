using API.Data;
using API.Dtos;
using API.Models;
using Microsoft.EntityFrameworkCore;
using API.Util;
using API.TipoRespuestas.RespuestasAutenticacion;

namespace API.Services;

/// <summary>
/// Clase que realiza toda la logica de negocio relacionada con la autenticacion de usuarios.
/// </summary>
/// <param name="db">Es el contexto de base de datos que se utiliza para acceder a los datos de la aplicacion</param>
/// <param name="registroService">Es un servicio que se utiliza para enviar correos de verificacion y otros correos relacionados con la autenticacion</param>
/// <param name="tokenService">Es un servicio que se utiliza para generar y validar tokens de acceso y refresco</param>
public sealed class AuthService(
    AetemeDbContext db,
    TokenService tokenService,
    RegistroService registroService)
{

    /// <summary>
    /// Inicia sesión con las credenciales proporcionadas.
    /// </summary>
    /// <param name="request">Es un objeto que contiene las credenciales de inicio de sesión</param>
    public async Task<AuthResultado> IniciarSesionAsync(
        LoginRequest request, CancellationToken cancellationToken = default)
    {

        // Buscamos al usario activo que posea el correo proporcionado
        var correo = MetodosUtil.NormalizarCorreo(request.Correo);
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

        // Generamos el refresh token y lo guardamos en la base de datos
        var (refreshToken, hash, expiracion) = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = hash,
            FechaExpiracion = expiracion
        });
        await db.SaveChangesAsync(cancellationToken);

        int accesTokenExpiresIn = (int)TokenService.AccessTokenLifetime.TotalSeconds;
        UsuarioDTO usuarioDTO = MapperService.ToUsuarioDTO(usuario);

        var accessToken = tokenService.GenerateAccessToken(usuario);
        return AuthResultado.Exito(new DataResponse(accessToken,refreshToken ,usuarioDTO , accesTokenExpiresIn));
    }

    /// <summary>
    /// Renueva la sesión. Devuelve null cuando el refresh token no existe, está vencido o fue revocado.
    /// En ese último caso revoca todos los tokens activos del usuario (familia).
    /// </summary>
    public async Task<AuthResultado> RenovarAsync(
        string refreshToken, CancellationToken cancellationToken = default)
    {

        // Trae los tokens con sus usuarios, pero trae solamente el token con el usuario que tenga el hash del refresh token recibido.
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
        var (nuevoRefreshToken, nuevoHash, expiracion) = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            IdUsuario = registro.IdUsuario,
            TokenHash = nuevoHash,
            FechaExpiracion = expiracion
        });

        await db.SaveChangesAsync(cancellationToken);

        int accesTokenExpiresIn = (int)TokenService.AccessTokenLifetime.TotalSeconds;
        UsuarioDTO usuarioDTO = MapperService.ToUsuarioDTO(registro.Usuario);

        var accessToken = tokenService.GenerateAccessToken(registro.Usuario);
        return AuthResultado.Exito(new DataResponse(accessToken, nuevoRefreshToken ,usuarioDTO , accesTokenExpiresIn));
    }
    
    /// <summary>
    /// Le quita al usuario el refresh token, de forma que ya no pueda obtener Acces Token
    /// </summary>
    /// <param name="refreshToken">Refresh Token del usuario que deseamos revocar</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task CerrarSesionAsync(string refreshToken, CancellationToken cancellationToken = default)
    {
        byte[] hash = TokenService.Hash(refreshToken);
        var objetoTokenCoincidente = await db.RefreshTokens
            .SingleOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);

        if (objetoTokenCoincidente is null || objetoTokenCoincidente.Revocado)
        {
            return;
        }

        objetoTokenCoincidente.Revocado = true;
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Revocamos todos los tokens que el usuario tenga relacionados.
    /// </summary>
    /// <param name="idUsuario">El usuario al que queremos revocarle los refresh tokens</param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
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

    /// <summary>
    /// Obtenemos un usuario
    /// </summary>
    /// <param name="idUsuario">ID del usuario que deseamos obtener</param>
    /// <param name="cancellationToken"></param>
    /// <returns>Un UsuarioDTO con la imformacion mapeada del usuario del ID pasado</returns>
    public async Task<UsuarioDTO?> ObtenerUsuarioActualAsync(
        int idUsuario, CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);
        return usuario is null ? null : MapperService.ToUsuarioDTO(usuario);
    }
}
