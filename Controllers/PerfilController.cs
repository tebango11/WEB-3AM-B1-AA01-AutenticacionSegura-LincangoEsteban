using System.Security.Claims;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers;

[Authorize]
public class PerfilController : Controller
{
    private readonly IServicioPerfil _perfil;

    public PerfilController(IServicioPerfil perfil) => _perfil = perfil;

    // El id sale SIEMPRE del claim del usuario autenticado: no existe forma de editar el perfil de otro.
    private string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var dto = await _perfil.ObtenerAsync(UsuarioId);
        if (dto is null) return NotFound();

        return View(new PerfilViewModel
        {
            NombreCompleto = dto.NombreCompleto,
            Correo = dto.Correo,
            Rol = dto.Rol,
            FechaRegistro = dto.FechaRegistro
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PerfilViewModel modelo)
    {
        // Solo se acepta el nombre; correo y rol se recargan desde la base (no se confía en el formulario).
        var dto = await _perfil.ObtenerAsync(UsuarioId);
        if (dto is null) return NotFound();
        modelo.Correo = dto.Correo;
        modelo.Rol = dto.Rol;
        modelo.FechaRegistro = dto.FechaRegistro;

        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _perfil.ActualizarNombreAsync(UsuarioId, modelo.NombreCompleto);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(modelo);
        }

        TempData["Mensaje"] = "Perfil actualizado correctamente.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult CambiarContrasena() => View(new CambiarContrasenaViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasena(CambiarContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _perfil.CambiarContrasenaAsync(UsuarioId, modelo.ContrasenaActual, modelo.NuevaContrasena);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(new CambiarContrasenaViewModel());
        }

        TempData["Mensaje"] = "Contraseña actualizada correctamente.";
        return RedirectToAction(nameof(Index));
    }
}
