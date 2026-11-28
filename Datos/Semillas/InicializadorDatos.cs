using AutenticacionSegura.Datos.Constantes;
using AutenticacionSegura.Datos.Contexto;
using AutenticacionSegura.Datos.Entidades;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AutenticacionSegura.Datos.Semillas;

/// <summary>
/// Inicialización controlada. Las contraseñas NUNCA están en el código ni en appsettings.json:
/// se leen de User Secrets o variables de entorno (Semilla:Administrador:*, Semilla:Prueba:Contrasena).
/// Si no están configuradas, el usuario correspondiente simplemente no se crea (y se registra una advertencia).
/// </summary>
public static class InicializadorDatos
{
    private static readonly (string Nombre, string Correo)[] ClientesDePrueba =
    {
        ("Cliente Prueba Uno", "cliente1@taller.test"),
        ("Cliente Prueba Dos", "cliente2@taller.test")
    };

    public static async Task EjecutarAsync(IServiceProvider servicios)
    {
        var config = servicios.GetRequiredService<IConfiguration>();
        var log = servicios.GetRequiredService<ILoggerFactory>().CreateLogger("InicializadorDatos");

        try
        {
            if (config.GetValue("Inicializacion:AplicarMigraciones", false))
            {
                await servicios.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            }

            var roles = servicios.GetRequiredService<RoleManager<IdentityRole>>();
            foreach (var rol in NombresRol.Todos)
            {
                if (!await roles.RoleExistsAsync(rol))
                    await roles.CreateAsync(new IdentityRole(rol));
            }

            var usuarios = servicios.GetRequiredService<UserManager<ApplicationUser>>();

            await CrearUsuarioAsync(usuarios, log,
                "Administrador Inicial",
                config["Semilla:Administrador:Correo"],
                config["Semilla:Administrador:Contrasena"],
                NombresRol.Administrador);

            var claveCuentasPrueba = config["Semilla:Prueba:Contrasena"];
            foreach (var (nombre, correo) in ClientesDePrueba)
            {
                await CrearUsuarioAsync(usuarios, log, nombre, correo, claveCuentasPrueba, NombresRol.Cliente);
            }
        }
        catch (Exception ex)
        {
            log.LogCritical(ex,
                "No se pudo inicializar la base de datos. Verifique la cadena de conexión y que existan las tablas " +
                "(migraciones: 'dotnet ef database update' o ejecute Scripts/01_PrepararBaseDatos.sql).");
            throw;
        }
    }

    private static async Task CrearUsuarioAsync(
        UserManager<ApplicationUser> usuarios, ILogger log,
        string nombre, string? correo, string? contrasena, string rol)
    {
        if (string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(contrasena))
        {
            log.LogWarning("Semilla omitida para el rol {Rol}: faltan correo o contraseña en User Secrets / variables de entorno.", rol);
            return;
        }

        if (await usuarios.FindByEmailAsync(correo) is not null) return;

        var usuario = new ApplicationUser
        {
            UserName = correo,
            Email = correo,
            EmailConfirmed = true,
            NombreCompleto = nombre,
            FechaRegistro = DateTime.UtcNow,
            Activo = true
        };

        var resultado = await usuarios.CreateAsync(usuario, contrasena);
        if (!resultado.Succeeded)
        {
            log.LogError("No se pudo crear {Correo}: {Errores}", correo,
                string.Join("; ", resultado.Errors.Select(e => e.Description)));
            return;
        }

        await usuarios.AddToRoleAsync(usuario, rol);
        log.LogInformation("Usuario semilla creado: {Correo} ({Rol})", correo, rol);
    }
}
