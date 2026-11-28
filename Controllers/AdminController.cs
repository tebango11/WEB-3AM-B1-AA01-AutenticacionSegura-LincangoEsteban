using System.Security.Claims;
using AutenticacionSegura.Datos.Constantes;
using AutenticacionSegura.Negocio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers;

/// <summary>Autorización en servidor: cualquier acción de este controller exige el rol Administrador.</summary>
[Authorize(Roles = NombresRol.Administrador)]
public class AdminController : Controller
{
    private readonly IServicioAdministracion _administracion;

    public AdminController(IServicioAdministracion administracion) => _administracion = administracion;

    private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Usuarios() => View(await _administracion.ListarUsuariosAsync());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarRol(string usuarioId, string rol)
    {
        var resultado = await _administracion.CambiarRolAsync(ActorId, usuarioId, rol);
        Notificar(resultado.Exitoso, "Rol actualizado correctamente.", resultado.Errores);
        return RedirectToAction(nameof(Usuarios));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(string usuarioId, bool activo)
    {
        var resultado = await _administracion.CambiarEstadoAsync(ActorId, usuarioId, activo);
        Notificar(resultado.Exitoso, activo ? "Cuenta habilitada." : "Cuenta deshabilitada.", resultado.Errores);
        return RedirectToAction(nameof(Usuarios));
    }

    private void Notificar(bool exito, string mensajeOk, IEnumerable<string> errores)
    {
        if (exito) TempData["Mensaje"] = mensajeOk;
        else TempData["Error"] = string.Join(" ", errores);
    }
}
