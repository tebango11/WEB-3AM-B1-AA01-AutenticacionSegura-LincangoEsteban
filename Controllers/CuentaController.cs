using AutenticacionSegura.Negocio.Dtos;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.Negocio.Resultados;
using AutenticacionSegura.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers;

/// <summary>Controller delgado: valida el modelo, delega en la capa de Negocio y decide la vista.</summary>
public class CuentaController : Controller
{
    private const string MensajeLoginGenerico =
        "No fue posible iniciar sesión. Verifique sus credenciales; tras varios intentos fallidos el acceso se bloquea temporalmente.";

    private readonly IServicioAutenticacion _autenticacion;
    private readonly IServicioRecuperacion _recuperacion;

    public CuentaController(IServicioAutenticacion autenticacion, IServicioRecuperacion recuperacion)
    {
        _autenticacion = autenticacion;
        _recuperacion = recuperacion;
    }

    // ───── Registro ─────
    [AllowAnonymous, HttpGet]
    public IActionResult Registro() => View(new RegistroViewModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Registro(RegistroViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _autenticacion.RegistrarAsync(
            new RegistroDto(modelo.Nombre, modelo.Correo, modelo.Contrasena));

        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(modelo);
        }

        TempData["Mensaje"] = "Cuenta creada correctamente. Ya puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    // ───── Login / Logout ─────
    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "AreaPersonal");
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _autenticacion.IniciarSesionAsync(
            new LoginDto(modelo.Correo, modelo.Contrasena, modelo.Recordarme));

        if (resultado == ResultadoLogin.Exitoso)
        {
            // Previene redirecciones abiertas
            if (!string.IsNullOrEmpty(modelo.ReturnUrl) && Url.IsLocalUrl(modelo.ReturnUrl))
                return LocalRedirect(modelo.ReturnUrl);
            return RedirectToAction("Index", "AreaPersonal");
        }

        if (resultado == ResultadoLogin.Deshabilitada)
        {
            ModelState.AddModelError(string.Empty, "Su cuenta está deshabilitada. Contacte a un administrador.");
            modelo.Contrasena = string.Empty;
            return View(modelo);
        }

        // Mismo mensaje para credenciales inválidas, cuenta inexistente o bloqueada.
        ModelState.AddModelError(string.Empty, MensajeLoginGenerico);
        modelo.Contrasena = string.Empty;
        return View(modelo);
    
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _autenticacion.CerrarSesionAsync();
        TempData["Mensaje"] = "Sesión cerrada correctamente.";
        return RedirectToAction(nameof(Login));
    }

    // ───── Recuperación ─────
    [AllowAnonymous, HttpGet]
    public IActionResult OlvideContrasena() => View(new OlvideContrasenaViewModel());

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> OlvideContrasena(OlvideContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        // El enlace se construye con el esquema/host de la petición real (ver guía: localhost vs despliegue público).
        await _recuperacion.SolicitarAsync(modelo.Correo, (correo, token) =>
            Url.Action(nameof(RestablecerContrasena), "Cuenta", new { correo, token }, Request.Scheme)!);

        return RedirectToAction(nameof(OlvideContrasenaConfirmacion));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult OlvideContrasenaConfirmacion() => View();

    [AllowAnonymous, HttpGet]
    public IActionResult RestablecerContrasena(string? correo, string? token)
    {
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(token))
            return View("EnlaceInvalido");

        return View(new RestablecerContrasenaViewModel { Correo = correo, Token = token });
    }

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerContrasena(RestablecerContrasenaViewModel modelo)
    {
        if (!ModelState.IsValid) return View(modelo);

        var resultado = await _recuperacion.RestablecerAsync(modelo.Correo, modelo.Token, modelo.NuevaContrasena);
        if (!resultado.Exitoso)
        {
            foreach (var error in resultado.Errores) ModelState.AddModelError(string.Empty, error);
            return View(modelo);
        }

        return RedirectToAction(nameof(RestablecerContrasenaConfirmacion));
    }

    [AllowAnonymous, HttpGet]
    public IActionResult RestablecerContrasenaConfirmacion() => View();

    // ───── Acceso denegado ─────
    [AllowAnonymous, HttpGet]
    public IActionResult AccesoDenegado()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }
}
