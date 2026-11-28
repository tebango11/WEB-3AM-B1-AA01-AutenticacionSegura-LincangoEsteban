namespace AutenticacionSegura.Infraestructura.Correo;

/// <summary>
/// Sección "Correo". Servidor/Puerto/RemitenteNombre pueden ir en appsettings.json;
/// Usuario, Clave y RemitenteCorreo van SOLO en User Secrets o variables de entorno (Correo__Clave).
/// </summary>
public class OpcionesCorreo
{
    public const string Seccion = "Correo";

    public string Servidor { get; set; } = string.Empty;
    public int Puerto { get; set; } = 587;
    public string Usuario { get; set; } = string.Empty;
    public string Clave { get; set; } = string.Empty;
    public string RemitenteNombre { get; set; } = "Taller Automotriz";
    public string RemitenteCorreo { get; set; } = string.Empty;
    public bool UsarStartTls { get; set; } = true;
}
