using AutenticacionSegura.Negocio.Dtos;
using AutenticacionSegura.Negocio.Resultados;

namespace AutenticacionSegura.Negocio.Interfaces;

public interface IServicioAutenticacion
{
    Task<ResultadoOperacion> RegistrarAsync(RegistroDto dto);
    Task<ResultadoLogin> IniciarSesionAsync(LoginDto dto);
    Task CerrarSesionAsync();
}

public interface IServicioRecuperacion
{
    /// <param name="construirEnlace">(correo, tokenCodificado) => URL absoluta. La construye la capa de presentación.</param>
    Task SolicitarAsync(string correo, Func<string, string, string> construirEnlace);
    Task<ResultadoOperacion> RestablecerAsync(string correo, string tokenCodificado, string nuevaContrasena);
}

public interface IServicioPerfil
{
    Task<PerfilDto?> ObtenerAsync(string usuarioId);
    Task<ResultadoOperacion> ActualizarNombreAsync(string usuarioId, string nombre);
    Task<ResultadoOperacion> CambiarContrasenaAsync(string usuarioId, string contrasenaActual, string nuevaContrasena);
}

public interface IServicioAdministracion
{
    Task<IReadOnlyList<UsuarioAdminDto>> ListarUsuariosAsync();
    Task<ResultadoOperacion> CambiarRolAsync(string actorId, string usuarioId, string nuevoRol);
    Task<ResultadoOperacion> CambiarEstadoAsync(string actorId, string usuarioId, bool activo);
}
