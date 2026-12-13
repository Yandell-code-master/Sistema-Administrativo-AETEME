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

        // Generamos el refresh token y lo guardamos en la base de datos
        var (refreshToken, hash, expiracion) = tokenService.GenerateRefreshToken();
        db.RefreshTokens.Add(new RefreshToken
        {
            IdUsuario = usuario.IdUsuario,
            TokenHash = hash,
            FechaExpiracion = expiracion
        });
        await db.SaveChangesAsync(cancellationToken);

        int accesTokenExpiresIn = (int)TokenService.AccessTokenLifetime.Seconds;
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

        int accesTokenExpiresIn = (int)TokenService.AccessTokenLifetime.Seconds;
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
    /// Informacion de la pagina Mi Pefil
    /// <param name="idUsuario">ID del usuario que queremos obtener la informacion para la pagina Mi Perfil</param>
    /// <returns>El objeto de transporte de informacion mapeado desde el usuario el cual pasamos el ID</returns
    /// </summary>
    public async Task<PerfilDTO?> ObtenerPerfilAsync(
        int idUsuario, CancellationToken cancellationToken = default)
    {
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);
        return usuario is null ? null : MapperService.ToPerfilResponse(usuario);
    }

    /// <summary>
    // Actualizacion de los datos que se muestran en la pagina Mi Perfil
    /// <param name="idUsuario">ID del usuario que se actualizara la informacion de Mi Perfil</param>
    /// <param name="request">La informacion nueva a la que se desea actualizar</param>
    /// </summary>
    public async Task<OperacionResultado> ActualizarPerfilAsync(
        int idUsuario,
        ActualizarPerfilRequest request,
        CancellationToken cancellationToken = default)
    {
        var nuevoNombre = request.NombreCompleto.Trim();
        var nuevoCorreo = RegistroService.NormalizarCorreo(request.Correo);

        // Encuentra al usuario en la base de datos
        var usuario = await db.Usuarios
            .SingleOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Activo, cancellationToken);

        if (usuario is null)
        {
            return OperacionResultado.NoEncontrado("No existe una cuenta activa con ese identificador.");
        }

        // Se verifica que la contraseña sea la correcta antes de proceder a cambiar los datos
        if (!PasswordHasher.Verify(request.ContrasenaActual, usuario.ContrasenaHash, usuario.ContrasenaSalt))
        {
            return OperacionResultado.Invalido("La contraseña es incorrecta actual es incorrecta.");
        }
        
        if (nuevoNombre.Length < 3 || nuevoNombre.Length > 80)
        {
            return OperacionResultado.Invalido("El nombre debe tener entre 3 y 80 caracteres.");
        }

        if (!PatronesRegulares.PATRON_NOMBRE_COMPLETO.IsMatch(nuevoNombre))
        {
            return OperacionResultado.Invalido("Solo se admiten letras, tildes, espacios, puntos y guiones.");
        }

        if (string.IsNullOrWhiteSpace(nuevoCorreo) || !PatronesRegulares.PATRON_CORREO.IsMatch(nuevoCorreo))
        {
            return OperacionResultado.Invalido("Ingrese una dirección de correo válida.");
        }


        bool estaCorreoEnUso = await db.Usuarios
            .AnyAsync(u => u.Correo == nuevoCorreo && u.IdUsuario != idUsuario, cancellationToken);
        if (estaCorreoEnUso)
        {
            return OperacionResultado.Conflicto("Ya existe una cuenta registrada con ese correo.");
        }
        
        var correoAnterior = usuario.Correo;
        usuario.NombreCompleto = nuevoNombre;
        usuario.Correo = nuevoCorreo;
        var fueCambiadoCorreo = !string.Equals(correoAnterior, nuevoNombre, StringComparison.Ordinal);
        if (fueCambiadoCorreo) // Cambiamos el estado de la verificacion solo en caso de que haya sido cambiado el mismo
        {
            usuario.CorreoVerificado = false;
        }

        await db.SaveChangesAsync(cancellationToken);

        // Enviamos de nuevo el correo de verificacion para verificar el nuevo correo
        if (fueCambiadoCorreo)
        {
            await registroService.EmitirYEnviarVerificacionAsync(usuario, cancellationToken);
        }

        // Registramos la accion en al auditoria
        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuario,
            Modulo = "Usuarios",
            Accion = $"Modificación de perfil: {nuevoCorreo}",
            Fecha = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);

        return OperacionResultado.Exito(
            fueCambiadoCorreo
                ? "Perfil actualizado. Se envió un correo de verificación al nuevo correo."
                : "Perfil actualizado correctamente.");
    }

    /// <summary>
    /// Actualiza la contraseña y cierra todas las sesiones abiertas revocando el refresh token.
    /// </summary>
    /// <param name="request">La solicitud de cambio de contraseña que contiene la contarseña anterior y la nueva</param>
    /// <param name="refreshTokenActual">El refresh token de la cuenta que pide el cambio de contraseña</param>
    /// <param name="idUsuario">El id del usuario que se desea cambiar la contraseña</param>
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

        bool sonContrasenasIguales = string.Equals(request.NuevaContrasena, request.ContrasenaActual, StringComparison.Ordinal);
        if (sonContrasenasIguales)
        {
            return OperacionResultado.Invalido("La nueva contraseña debe ser distinta de la actual.");
        }

        if (!PasswordPolicy.EsValida(request.NuevaContrasena))
        {
            return OperacionResultado.Invalido("La contraseña debe tener al menos 8 caracteres e incluir una mayúscula, un número y un símbolo.");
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
    /// Realiza la baja logica de una cuenta de administrador y sus refresh tokens
    /// </summary>
    /// <param name="request">La solicitud de dar de baja que viene con la contraseña actual del usuario</param>
    /// <param name="idUsuario">El ID del usuairo al que se le desea cambiar la contraseña</param>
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

        // Quita los refresh tokens que tengas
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
