using AutenticacionSegura.Datos.Constantes;
using AutenticacionSegura.Datos.Entidades;
using AutenticacionSegura.Datos.Repositorios;
using AutenticacionSegura.Negocio.Dtos;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.Negocio.Resultados;
using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Negocio.Servicios;

public class ServicioAdministracion : IServicioAdministracion
{
    private const string MensajeUltimoAdmin =
        "Operación rechazada: debe existir al menos un administrador activo y habilitado.";
    private const string MensajeSinPermiso = "No tiene permisos para realizar esta operación.";

    private readonly UserManager<ApplicationUser> _usuarios;
    private readonly IRepositorioUsuarios _repositorio;

    public ServicioAdministracion(UserManager<ApplicationUser> usuarios, IRepositorioUsuarios repositorio)
    {
        _usuarios = usuarios;
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<UsuarioAdminDto>> ListarUsuariosAsync()
    {
        var ahora = DateTimeOffset.UtcNow;
        var lista = await _repositorio.ListarConRolAsync();
        return lista.Select(u => new UsuarioAdminDto(
            u.Id, u.NombreCompleto, u.Correo, u.Rol ?? "Sin rol", u.Activo,
            u.FinBloqueo.HasValue && u.FinBloqueo > ahora, u.FechaRegistro)).ToList();
    }

    public async Task<ResultadoOperacion> CambiarRolAsync(string actorId, string usuarioId, string nuevoRol)
    {
        // Defensa en profundidad: además de [Authorize(Roles)] en el controller, el servicio verifica al actor.
        if (!await EsAdministradorActivoAsync(actorId))
            return ResultadoOperacion.Falla(MensajeSinPermiso);

        if (!NombresRol.Todos.Contains(nuevoRol))
            return ResultadoOperacion.Falla("El rol indicado no es válido.");

        var usuario = await _usuarios.FindByIdAsync(usuarioId);
        if (usuario is null) return ResultadoOperacion.Falla("Usuario no encontrado.");

        var rolesActuales = (await _usuarios.GetRolesAsync(usuario)).ToList();
        if (rolesActuales.Count == 1 && rolesActuales[0] == nuevoRol)
            return ResultadoOperacion.Ok();

        var eraAdministrador = rolesActuales.Contains(NombresRol.Administrador);
        if (eraAdministrador && nuevoRol != NombresRol.Administrador && usuario.Activo
            && await _repositorio.ContarAdministradoresActivosAsync() <= 1)
        {
            return ResultadoOperacion.Falla(MensajeUltimoAdmin);
        }

        if (rolesActuales.Count > 0)
        {
            var quitar = await _usuarios.RemoveFromRolesAsync(usuario, rolesActuales);
            if (!quitar.Succeeded)
                return ResultadoOperacion.Falla(quitar.Errors.Select(e => e.Description));
        }

        var agregar = await _usuarios.AddToRoleAsync(usuario, nuevoRol);
        if (!agregar.Succeeded)
        {
            if (rolesActuales.Count > 0) await _usuarios.AddToRolesAsync(usuario, rolesActuales); // compensación
            return ResultadoOperacion.Falla(agregar.Errors.Select(e => e.Description));
        }

        // Obliga a que la cookie del usuario afectado se revalide con el nuevo rol.
        await _usuarios.UpdateSecurityStampAsync(usuario);
        return ResultadoOperacion.Ok();
    }

    public async Task<ResultadoOperacion> CambiarEstadoAsync(string actorId, string usuarioId, bool activo)
    {
        if (!await EsAdministradorActivoAsync(actorId))
            return ResultadoOperacion.Falla(MensajeSinPermiso);

        if (!activo && actorId == usuarioId)
            return ResultadoOperacion.Falla("No puede deshabilitar su propia cuenta.");

        var usuario = await _usuarios.FindByIdAsync(usuarioId);
        if (usuario is null) return ResultadoOperacion.Falla("Usuario no encontrado.");
        if (usuario.Activo == activo) return ResultadoOperacion.Ok();

        if (!activo && await _usuarios.IsInRoleAsync(usuario, NombresRol.Administrador)
            && await _repositorio.ContarAdministradoresActivosAsync() <= 1)
        {
            return ResultadoOperacion.Falla(MensajeUltimoAdmin);
        }

        usuario.Activo = activo;
        var r = await _usuarios.UpdateAsync(usuario);
        if (!r.Succeeded) return ResultadoOperacion.Falla(r.Errors.Select(e => e.Description));

        // Al deshabilitar se invalidan sus cookies activas (se cierra su sesión en el siguiente request).
        if (!activo) await _usuarios.UpdateSecurityStampAsync(usuario);
        return ResultadoOperacion.Ok();
    }

    private async Task<bool> EsAdministradorActivoAsync(string usuarioId)
    {
        var actor = await _usuarios.FindByIdAsync(usuarioId);
        return actor is not null && actor.Activo && await _usuarios.IsInRoleAsync(actor, NombresRol.Administrador);
    }
}
