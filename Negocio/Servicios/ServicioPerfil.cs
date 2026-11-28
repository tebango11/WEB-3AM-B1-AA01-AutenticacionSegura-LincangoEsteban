using AutenticacionSegura.Datos.Entidades;
using AutenticacionSegura.Negocio.Dtos;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.Negocio.Resultados;
using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Negocio.Servicios;

/// <summary>Opera siempre sobre el usuarioId del usuario autenticado (nunca sobre un id enviado por el cliente).</summary>
public class ServicioPerfil : IServicioPerfil
{
    private readonly UserManager<ApplicationUser> _usuarios;
    private readonly SignInManager<ApplicationUser> _sesion;

    public ServicioPerfil(UserManager<ApplicationUser> usuarios, SignInManager<ApplicationUser> sesion)
    {
        _usuarios = usuarios;
        _sesion = sesion;
    }

    public async Task<PerfilDto?> ObtenerAsync(string usuarioId)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId);
        if (usuario is null) return null;

        var roles = await _usuarios.GetRolesAsync(usuario);
        return new PerfilDto(usuario.Id, usuario.NombreCompleto, usuario.Email ?? "",
            roles.FirstOrDefault() ?? "Sin rol", usuario.FechaRegistro);
    }

    public async Task<ResultadoOperacion> ActualizarNombreAsync(string usuarioId, string nombre)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId);
        if (usuario is null) return ResultadoOperacion.Falla("Usuario no encontrado.");

        usuario.NombreCompleto = nombre.Trim();
        var r = await _usuarios.UpdateAsync(usuario);
        return r.Succeeded ? ResultadoOperacion.Ok() : ResultadoOperacion.Falla(r.Errors.Select(e => e.Description));
    }

    public async Task<ResultadoOperacion> CambiarContrasenaAsync(string usuarioId, string contrasenaActual, string nuevaContrasena)
    {
        var usuario = await _usuarios.FindByIdAsync(usuarioId);
        if (usuario is null) return ResultadoOperacion.Falla("Usuario no encontrado.");

        // Verifica la contraseña actual; si es incorrecta NO se modifica nada.
        var r = await _usuarios.ChangePasswordAsync(usuario, contrasenaActual, nuevaContrasena);
        if (!r.Succeeded)
            return ResultadoOperacion.Falla(r.Errors.Select(e => e.Description).Distinct());

        // El SecurityStamp cambió: se renueva la cookie del usuario actual para que no pierda su sesión.
        await _sesion.RefreshSignInAsync(usuario);
        return ResultadoOperacion.Ok();
    }
}
