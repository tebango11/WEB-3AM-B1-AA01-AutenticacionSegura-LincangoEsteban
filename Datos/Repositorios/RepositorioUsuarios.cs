using AutenticacionSegura.Datos.Constantes;
using AutenticacionSegura.Datos.Contexto;
using AutenticacionSegura.Datos.Modelos;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Datos.Repositorios;

/// <summary>Consultas de solo lectura que Identity no ofrece directamente. Los controllers nunca acceden a esta capa.</summary>
public class RepositorioUsuarios : IRepositorioUsuarios
{
    private readonly AppDbContext _contexto;

    public RepositorioUsuarios(AppDbContext contexto) => _contexto = contexto;

    public async Task<List<UsuarioConRol>> ListarConRolAsync(CancellationToken ct = default)
    {
        return await (
            from u in _contexto.Users.AsNoTracking()
            orderby u.NombreCompleto
            select new UsuarioConRol(
                u.Id,
                u.NombreCompleto,
                u.Email ?? "",
                u.Activo,
                u.LockoutEnd,
                u.FechaRegistro,
                (from ur in _contexto.UserRoles
                 join r in _contexto.Roles on ur.RoleId equals r.Id
                 where ur.UserId == u.Id
                 select r.Name).FirstOrDefault()))
            .ToListAsync(ct);
    }

    public async Task<int> ContarAdministradoresActivosAsync(CancellationToken ct = default)
    {
        return await (
            from ur in _contexto.UserRoles
            join r in _contexto.Roles on ur.RoleId equals r.Id
            join u in _contexto.Users on ur.UserId equals u.Id
            where r.Name == NombresRol.Administrador && u.Activo
            select u.Id)
            .CountAsync(ct);
    }
}
