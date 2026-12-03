# AA01 — Módulo integral de autenticación y seguridad (Mantenimiento Automotriz)

Programación Web I · Instituto Superior Tecnológico Cordillera · Desarrollo de Software
Repositorio: `WEB-3AM-B1-AA01-AutenticacionSegura-LincangoEsteban`

Módulo real de identidad para un taller mecánico/concesionario: registro, login/logout, «Recordarme», recuperación de contraseña por **correo real**, perfil y administración de usuarios/roles. **Alcance:** solo identidad y seguridad (no incluye página institucional ni CRUD de mantenimientos).

## Tecnologías

.NET 10· ASP.NET Core MVC · ASP.NET Core Identity · Entity Framework Core 8 · SQL Server · MailKit (SMTP) · Bootstrap 5

## Arquitectura (3 capas lógicas por carpetas)

```
Presentación  Controllers/  Views/  ViewModels/        → solo orquesta y valida el modelo
     │
Negocio       Negocio/Interfaces  Servicios  Dtos      → reglas de negocio (IServicio*, IEmailService)
     │
Datos         Datos/Entidades  Contexto  Repositorios  Semillas   → EF Core + Identity (SQL Server)

Infraestructura/Correo/ServicioCorreoSmtp.cs           → implementación REAL de IEmailService (SMTP)
```

Los Controllers no contienen reglas de negocio ni consultas; dependen solo de interfaces de `Negocio`. La infraestructura de correo se inyecta por `IEmailService`.

### Estructura de archivos

```
├── AutenticacionSegura.csproj
├── Program.cs                      # Identity, cookies, lockout, antiforgery, DI
├── appsettings.json                # SIN secretos
├── Controllers/                    # Home, Cuenta, Perfil, AreaPersonal, Admin
├── ViewModels/
├── Views/                          # Cuenta, Perfil, AreaPersonal, Admin, Shared
├── Negocio/                        # Interfaces, Servicios, Dtos, Resultados, Identidad
├── Datos/                          # Entidades, Contexto, Repositorios, Semillas, Constantes
├── Infraestructura/Correo/         # OpcionesCorreo, ServicioCorreoSmtp
├── Scripts/01_PrepararBaseDatos.sql
└── docs/                           # GUIA_CONFIGURACION_SEGURA.md, CHECKLIST_PRUEBAS.md
```

## Paquetes NuGet

`Microsoft.AspNetCore.Identity.EntityFrameworkCore` · `Microsoft.EntityFrameworkCore.SqlServer` · `Microsoft.EntityFrameworkCore.Design` · `Microsoft.EntityFrameworkCore.Tools` · `MailKit`

(Para otra versión de .NET cambie `TargetFramework` y alinee las versiones 8.0.x de los paquetes de EF/Identity.)

## Puesta en marcha

1. **Requisitos:** .NET SDK 8, SQL Server/LocalDB, `dotnet tool install --global dotnet-ef`, certificado de desarrollo (`dotnet dev-certs https --trust`).
2. **Secretos** (no se versionan; detalle en [`docs/GUIA_CONFIGURACION_SEGURA.md`](docs/GUIA_CONFIGURACION_SEGURA.md)):
   ```bash
   dotnet user-secrets set "Correo:Usuario" "<cuenta-de-prueba>"
   dotnet user-secrets set "Correo:Clave" "<contraseña-de-aplicación>"
   dotnet user-secrets set "Correo:RemitenteCorreo" "<cuenta-de-prueba>"
   dotnet user-secrets set "Semilla:Administrador:Correo" "admin@taller.test"
   dotnet user-secrets set "Semilla:Administrador:Contrasena" "<clave-admin-ficticia>"
   dotnet user-secrets set "Semilla:Prueba:Contrasena" "<clave-prueba-ficticia>"
   ```
3. **Base de datos** (elija una ruta):
   ```bash
   dotnet ef migrations add Inicial -o Datos/Migraciones
   dotnet ef database update
   ```
   o ejecute `Scripts/01_PrepararBaseDatos.sql` y ponga `Inicializacion:AplicarMigraciones = false`.
4. **Ejecutar:** `dotnet run` → `https://localhost:7120`

## Usuarios ficticios de prueba

Se crean automáticamente al iniciar (si las contraseñas están definidas en User Secrets). Las contraseñas **no** están en el repositorio.

| Correo | Rol | Contraseña |
|---|---|---|
| `admin@taller.test` | Administrador | la definida en `Semilla:Administrador:Contrasena` |
| `cliente1@taller.test` | Cliente | la definida en `Semilla:Prueba:Contrasena` |
| `cliente2@taller.test` | Cliente | la definida en `Semilla:Prueba:Contrasena` |

> Los dominios `.test` no reciben correo. Para el caso 5 (recuperación) regístrese con un buzón real de prueba.

## Funcionalidades

| Requisito | Dónde |
|---|---|
| Registro (rol Cliente forzado) | `ServicioAutenticacion.RegistrarAsync` |
| Login genérico + lockout + «Recordarme» | `ServicioAutenticacion`, `Program.cs` |
| Hash de contraseñas | `PasswordHasher` de Identity (PBKDF2 + sal) |
| Recuperación por correo real | `ServicioRecuperacion` + `ServicioCorreoSmtp` |
| Perfil y cambio de contraseña con clave actual | `ServicioPerfil`, `PerfilController` |
| Roles, habilitar/deshabilitar, último admin | `ServicioAdministracion`, `AdminController` |
| Autorización en servidor | `[Authorize]`, `[Authorize(Roles)]`, vista Acceso Denegado (403) |
| Antiforgery, HttpOnly/Secure/SameSite | `Program.cs` |

## Pruebas

Ver [`docs/CHECKLIST_PRUEBAS.md`](docs/CHECKLIST_PRUEBAS.md) (14 casos mínimos + pruebas adicionales).

## Seguridad del repositorio

Sin contraseñas, tokens ni claves SMTP/API. `appsettings.json` solo contiene valores no sensibles. `.gitignore` excluye `bin/`, `obj/` y archivos de secretos.
