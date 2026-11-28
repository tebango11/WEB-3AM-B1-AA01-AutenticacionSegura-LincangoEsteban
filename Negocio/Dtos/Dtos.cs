namespace AutenticacionSegura.Negocio.Dtos;

public record RegistroDto(string Nombre, string Correo, string Contrasena);

public record LoginDto(string Correo, string Contrasena, bool Recordarme);

public record PerfilDto(string Id, string NombreCompleto, string Correo, string Rol, DateTime FechaRegistro);

public record UsuarioAdminDto(
    string Id,
    string NombreCompleto,
    string Correo,
    string Rol,
    bool Activo,
    bool Bloqueado,
    DateTime FechaRegistro);
