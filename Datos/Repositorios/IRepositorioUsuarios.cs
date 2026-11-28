using AutenticacionSegura.Datos.Modelos;

namespace AutenticacionSegura.Datos.Repositorios;

public interface IRepositorioUsuarios
{
    Task<List<UsuarioConRol>> ListarConRolAsync(CancellationToken ct = default);
    Task<int> ContarAdministradoresActivosAsync(CancellationToken ct = default);
}
