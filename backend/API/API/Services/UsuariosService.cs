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
    /// Cuentas activas del resto del equipo. La cuenta del SuperAdministrador que consulta
    /// no se incluye: la propia cuenta se administra desde Mi Perfil (Diseño.docx).
    /// </summary>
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
    /// Baja lógica de otra cuenta de Administrador: Activo = false, revocación de sus
    /// refresh tokens y registro en auditoría. Nunca se aplica a la cuenta propia.
    /// </summary>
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
