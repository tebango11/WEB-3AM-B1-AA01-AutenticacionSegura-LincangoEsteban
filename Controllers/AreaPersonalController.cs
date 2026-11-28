using System.Security.Claims;
using AutenticacionSegura.Negocio.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers;

[Authorize]
public class AreaPersonalController : Controller
{
    private readonly IServicioPerfil _perfil;

    public AreaPersonalController(IServicioPerfil perfil) => _perfil = perfil;

    public async Task<IActionResult> Index()
    {
        var dto = await _perfil.ObtenerAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return dto is null ? NotFound() : View(dto);
    }
}
