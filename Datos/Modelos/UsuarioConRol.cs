namespace AutenticacionSegura.Datos.Modelos;

public record UsuarioConRol(
    string Id,
    string NombreCompleto,
    string Correo,
    bool Activo,
    DateTimeOffset? FinBloqueo,
    DateTime FechaRegistro,
    string? Rol);
