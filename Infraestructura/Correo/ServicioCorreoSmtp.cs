using AutenticacionSegura.Negocio.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace AutenticacionSegura.Infraestructura.Correo;

/// <summary>Envío REAL por SMTP (MailKit). No existe modo simulado: si falta configuración, falla con un mensaje claro.</summary>
public class ServicioCorreoSmtp : IEmailService
{
    private readonly OpcionesCorreo _opciones;
    private readonly ILogger<ServicioCorreoSmtp> _log;

    public ServicioCorreoSmtp(IOptions<OpcionesCorreo> opciones, ILogger<ServicioCorreoSmtp> log)
    {
        _opciones = opciones.Value;
        _log = log;
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(_opciones.Servidor) ||
            string.IsNullOrWhiteSpace(_opciones.Usuario) ||
            string.IsNullOrWhiteSpace(_opciones.Clave) ||
            string.IsNullOrWhiteSpace(_opciones.RemitenteCorreo))
        {
            throw new InvalidOperationException(
                "Configuración SMTP incompleta. Defina Correo:Servidor, Correo:Usuario, Correo:Clave y " +
                "Correo:RemitenteCorreo mediante User Secrets o variables de entorno.");
        }

        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(_opciones.RemitenteNombre, _opciones.RemitenteCorreo));
        mensaje.To.Add(MailboxAddress.Parse(destinatario));
        mensaje.Subject = asunto;
        mensaje.Body = new BodyBuilder { HtmlBody = cuerpoHtml }.ToMessageBody();

        using var cliente = new SmtpClient();
        var seguridad = _opciones.UsarStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.SslOnConnect;

        await cliente.ConnectAsync(_opciones.Servidor, _opciones.Puerto, seguridad, ct);
        await cliente.AuthenticateAsync(_opciones.Usuario, _opciones.Clave, ct);
        await cliente.SendAsync(mensaje, ct);
        await cliente.DisconnectAsync(true, ct);

        _log.LogInformation("Correo enviado correctamente por SMTP.");
    }
}
