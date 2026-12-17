using API.Data;
using API.Dtos;
using API.Models;
using Microsoft.EntityFrameworkCore;
using API.Util;
using API.TipoRespuestas.RespuestasUsuarios;

namespace API.Services;

/// <summary>
/// Contiene toda la logica de negocio necesaria para administrar a los usuarios
/// </summary>
/// <param name="db">El contexto de la base de datos</param>
/// <param name="registroService">Objeto con la logica de negocio de registro</param>
/// <param name="tokenService">Objeto que administra los tokens</param>
public sealed class UsuariosService(
    AetemeDbContext db,
    RegistroService registroService,
    TokenService tokenService)
{
    /// <summary>
    /// Nos da una lista de los usuarios menos el que hizo la peticion que es el SuperAdministador
    /// </summary>
    /// <param name="idUsuarioActor">El ID del usuario administrador, se usa para excluirlo de la lista</param>
    public async Task<IReadOnlyList<UsuarioListadoResponse>> ListarAsync(
        int idUsuarioActor,
        CancellationToken cancellationToken = default)
    {
        return await db.Usuarios
            .AsNoTracking()
            .Where(u => u.Activo && u.IdUsuario != idUsuarioActor)
            .OrderBy(u => u.NombreCompleto)
            .Select(u => new UsuarioListadoResponse
            {
                IdUsuario = u.IdUsuario,
                NombreCompleto = u.NombreCompleto,
                Correo = u.Correo
            })
            .ToListAsync(cancellationToken);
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
    /// Elimina de forma logica la cuenta de un usuario 
    /// </summary>
    /// <param name="idUsuario">El ID del usuario que se quiere eliminar</param>
    /// <returns>Un objeto OperacionResultado con el tipo de resultado que sucedio</returns>
    public async Task<OperacionResultado> DarDeBajaAsync(
        int idUsuario,
        int idUsuarioActor,
        CancellationToken cancellationToken = default)
    {
        if (idUsuario == idUsuarioActor)
        {
            return OperacionResultado.Conflicto(
                "No puede dar de baja su propia cuenta desde esta pantalla.");
        }

        var usuario = await db.Usuarios.SingleOrDefaultAsync(
            u => u.IdUsuario == idUsuario && u.Activo,
            cancellationToken);

        if (usuario is null)
        {
            return OperacionResultado.NoEncontrado(
                "No existe una cuenta activa con ese identificador.");
        }

        if (usuario.Rol != RolUsuario.Administrador)
        {
            return OperacionResultado.Conflicto(
                "Solo se pueden dar de baja otras cuentas de Administradores.");
        }

        usuario.Activo = false;

        // La cuenta dada de baja no debe poder renovar la sesión que tuviera abierta.
        var tokensActivos = await db.RefreshTokens
            .Where(t => t.IdUsuario == idUsuario && !t.Revocado)
            .ToListAsync(cancellationToken);

        foreach (var token in tokensActivos)
        {
            token.Revocado = true;
        }

        db.RegistrosAuditoria.Add(new RegistroAuditoria
        {
            IdUsuario = idUsuarioActor,
            Modulo = "Usuarios",
            Accion = $"Baja lógica de administrador: {usuario.Correo}",
            Fecha = DateTime.UtcNow
        });

        await db.SaveChangesAsync(cancellationToken);
        return OperacionResultado.Eliminado("Cuenta dada de baja correctamente.");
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
        var nuevoCorreo = MetodosUtil.NormalizarCorreo(request.Correo);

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
            return OperacionResultado.Invalido("La contraseña actual es incorrecta.");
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
        var fueCambiadoCorreo = !string.Equals(correoAnterior, nuevoCorreo, StringComparison.Ordinal);
        if (fueCambiadoCorreo) // Cambiamos el estado de la verificacion solo en caso de que haya sido cambiado el mismo
        {
            usuario.CorreoVerificado = false;
            // Los enlaces enviados al correo anterior no deben poder verificar el nuevo
            await tokenService.InvalidarTokensVerificacionCorreoActivosAsync(idUsuario, cancellationToken);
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
}
