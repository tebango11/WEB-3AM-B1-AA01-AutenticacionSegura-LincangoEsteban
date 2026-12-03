using AutenticacionSegura.Datos.Constantes;
using AutenticacionSegura.Datos.Entidades;
using AutenticacionSegura.Negocio.Dtos;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.Negocio.Resultados;
using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Negocio.Servicios;

public class ServicioAutenticacion : IServicioAutenticacion
{
    private readonly UserManager<ApplicationUser> _usuarios;
    private readonly SignInManager<ApplicationUser> _sesion;
    private readonly ILogger<ServicioAutenticacion> _log;

    public ServicioAutenticacion(
        UserManager<ApplicationUser> usuarios,
        SignInManager<ApplicationUser> sesion,
        ILogger<ServicioAutenticacion> log)
    {
        _usuarios = usuarios;
        _sesion = sesion;
        _log = log;
    }

    public async Task<ResultadoOperacion> RegistrarAsync(RegistroDto dto)
    {
        var correo = dto.Correo.Trim();

        var usuario = new ApplicationUser
        {
            UserName = correo,
            Email = correo,
            NombreCompleto = dto.Nombre.Trim(),
            FechaRegistro = DateTime.UtcNow,
            Activo = true
        };

        // Identity aplica la política de contraseña, unicidad de correo y genera el hash (PBKDF2 + sal).
        var creado = await _usuarios.CreateAsync(usuario, dto.Contrasena);
        if (!creado.Succeeded)
            return ResultadoOperacion.Falla(creado.Errors.Select(e => e.Description).Distinct());

        // Regla de negocio: el registro público SIEMPRE asigna Cliente (el rol no viene del formulario).
        var rol = await _usuarios.AddToRoleAsync(usuario, NombresRol.Cliente);
        if (!rol.Succeeded)
        {
            _log.LogError("No se pudo asignar el rol Cliente a {Id}. Se revierte el registro.", usuario.Id);
            await _usuarios.DeleteAsync(usuario);
            return ResultadoOperacion.Falla("No fue posible completar el registro. Intente nuevamente.");
        }

        return ResultadoOperacion.Ok();
    }

    public async Task<ResultadoLogin> IniciarSesionAsync(LoginDto dto)
    {
        var usuario = await _usuarios.FindByEmailAsync(dto.Correo.Trim());

        if (usuario is null)
            return ResultadoLogin.Fallido;

        // Solo se informa que está deshabilitada si la contraseña es correcta.
        if (!usuario.Activo)
            return await _usuarios.CheckPasswordAsync(usuario, dto.Contrasena)
                ? ResultadoLogin.Deshabilitada
                : ResultadoLogin.Fallido;

        var resultado = await _sesion.PasswordSignInAsync(
            usuario, dto.Contrasena, isPersistent: dto.Recordarme, lockoutOnFailure: true);

        if (resultado.Succeeded) return ResultadoLogin.Exitoso;
        if (resultado.IsLockedOut)
        {
            _log.LogWarning("Cuenta {Id} bloqueada temporalmente por intentos fallidos.", usuario.Id);
            return ResultadoLogin.Bloqueado;
        }
        return ResultadoLogin.Fallido;
    }

    public Task CerrarSesionAsync() => _sesion.SignOutAsync();
}
