using API.Data;
using API.Dtos;
using API.Models;
using Microsoft.EntityFrameworkCore;

namespace API.Services;

/// <summary>
/// Consulta y baja lógica de las cuentas administrativas que administra el
/// SuperAdministrador desde Gestión de Usuarios (RF-SU-01.02 y RF-SU-01.02.02).
/// </summary>
public sealed class UsuariosService(AetemeDbContext db)
{
    /// <summary>
    /// Nos da una lsita de los usuarios menos el que hizo la peticion que es el SuperAdministador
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
}
