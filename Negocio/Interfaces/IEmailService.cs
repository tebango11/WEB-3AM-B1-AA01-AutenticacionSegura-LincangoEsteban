namespace AutenticacionSegura.Negocio.Interfaces;

/// <summary>Contrato de envío de correo. La implementación real (SMTP) vive en Infraestructura.</summary>
public interface IEmailService
{
    Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml, CancellationToken ct = default);
}
