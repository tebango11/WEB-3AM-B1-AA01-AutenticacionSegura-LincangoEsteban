using System.Net;
using System.Text;
using AutenticacionSegura.Datos.Entidades;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.Negocio.Resultados;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace AutenticacionSegura.Negocio.Servicios;

public class ServicioRecuperacion : IServicioRecuperacion
{
    private const string MensajeEnlaceInvalido =
        "El enlace de recuperación no es válido, ya fue utilizado o expiró. Solicite uno nuevo.";

    private readonly UserManager<ApplicationUser> _usuarios;
    private readonly IEmailService _correo;
    private readonly DataProtectionTokenProviderOptions _opcionesToken;
    private readonly ILogger<ServicioRecuperacion> _log;

    public ServicioRecuperacion(
        UserManager<ApplicationUser> usuarios,
        IEmailService correo,
        IOptions<DataProtectionTokenProviderOptions> opcionesToken,
        ILogger<ServicioRecuperacion> log)
    {
        _usuarios = usuarios;
        _correo = correo;
        _opcionesToken = opcionesToken.Value;
        _log = log;
    }

    public async Task SolicitarAsync(string correo, Func<string, string, string> construirEnlace)
    {
        var usuario = await _usuarios.FindByEmailAsync(correo.Trim());

        // La respuesta al usuario es la misma exista o no la cuenta (evita enumeración de correos).
        if (usuario is null || !usuario.Activo || string.IsNullOrWhiteSpace(usuario.Email))
            return;

        var token = await _usuarios.GeneratePasswordResetTokenAsync(usuario);
        var tokenCodificado = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
        var enlace = construirEnlace(usuario.Email, tokenCodificado);
        var minutos = (int)_opcionesToken.TokenLifespan.TotalMinutes;

        var cuerpo = $@"
<div style=""font-family:Arial,sans-serif;max-width:520px;margin:auto"">
  <h2 style=""color:#1f2937"">Recuperación de contraseña</h2>
  <p>Hola {WebUtility.HtmlEncode(usuario.NombreCompleto)},</p>
  <p>Recibimos una solicitud para restablecer la contraseña de tu cuenta en el sistema del taller.</p>
  <p><a href=""{WebUtility.HtmlEncode(enlace)}""
        style=""display:inline-block;background:#0d6efd;color:#fff;padding:10px 18px;border-radius:6px;text-decoration:none"">
     Crear nueva contraseña</a></p>
  <p>Este enlace es de un solo uso y vence en <strong>{minutos} minutos</strong>.</p>
  <p style=""color:#6b7280;font-size:13px"">Si no solicitaste este cambio, ignora este mensaje: tu contraseña no será modificada.</p>
</div>";

        try
        {
            await _correo.EnviarAsync(usuario.Email, "Recuperación de contraseña - Taller Automotriz", cuerpo);
        }
        catch (Exception ex)
        {
            // No se informa al usuario (evita enumeración) pero queda registrado para el administrador.
            _log.LogError(ex, "Falló el envío del correo de recuperación a la cuenta {Id}.", usuario.Id);
        }
    }

    public async Task<ResultadoOperacion> RestablecerAsync(string correo, string tokenCodificado, string nuevaContrasena)
    {
        var usuario = await _usuarios.FindByEmailAsync(correo.Trim());
        if (usuario is null || !usuario.Activo)
            return ResultadoOperacion.Falla(MensajeEnlaceInvalido);

        string token;
        try
        {
            token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(tokenCodificado));
        }
        catch (Exception ex) when (ex is FormatException or ArgumentException)
        {
            return ResultadoOperacion.Falla(MensajeEnlaceInvalido);
        }

        // ResetPasswordAsync valida firma + vencimiento + SecurityStamp y, al tener éxito, cambia el hash
        // y el SecurityStamp: el mismo token queda inutilizable (rechaza reutilización).
        var resultado = await _usuarios.ResetPasswordAsync(usuario, token, nuevaContrasena);
        if (!resultado.Succeeded)
        {
            if (resultado.Errors.Any(e => e.Code == "InvalidToken"))
                return ResultadoOperacion.Falla(MensajeEnlaceInvalido);

            return ResultadoOperacion.Falla(resultado.Errors.Select(e => e.Description).Distinct());
        }

        await _usuarios.ResetAccessFailedCountAsync(usuario);
        await _usuarios.SetLockoutEndDateAsync(usuario, null);
        return ResultadoOperacion.Ok();
    }
}
