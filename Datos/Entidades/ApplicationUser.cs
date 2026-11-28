using Microsoft.AspNetCore.Identity;

namespace AutenticacionSegura.Datos.Entidades;

/// <summary>Usuario del sistema. Extiende IdentityUser (hash, SecurityStamp y lockout los gestiona Identity).</summary>
public class ApplicationUser : IdentityUser
{
    public string NombreCompleto { get; set; } = string.Empty;
    public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

    /// <summary>Cuenta habilitada por un administrador. false = no puede iniciar sesión.</summary>
    public bool Activo { get; set; } = true;
}
