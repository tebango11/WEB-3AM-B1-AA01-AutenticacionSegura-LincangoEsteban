# Guía de configuración segura — AA01

## 1. Secretos: nunca en el repositorio

`appsettings.json` solo contiene valores **no sensibles** (servidor SMTP, puerto, tiempos). Todo lo demás se define así:

### Opción A — User Secrets (recomendada en desarrollo)

Ejecutar desde la carpeta del proyecto (donde está `AutenticacionSegura.csproj`):

```bash
dotnet user-secrets init   # ya viene con UserSecretsId; es seguro repetirlo

# Correo real (SMTP)
dotnet user-secrets set "Correo:Usuario"         "tu.cuenta.de.prueba@gmail.com"
dotnet user-secrets set "Correo:Clave"           "CONTRASENA_DE_APLICACION_16_CARACTERES"
dotnet user-secrets set "Correo:RemitenteCorreo" "tu.cuenta.de.prueba@gmail.com"

# Semilla (administrador inicial y cuentas ficticias)
dotnet user-secrets set "Semilla:Administrador:Correo"     "admin@taller.test"
dotnet user-secrets set "Semilla:Administrador:Contrasena" "Admin#Taller2026"
dotnet user-secrets set "Semilla:Prueba:Contrasena"        "Prueba#Taller2026"
```

Los secretos quedan en `%APPDATA%\Microsoft\UserSecrets\<id>\secrets.json` (Windows) o `~/.microsoft/usersecrets/<id>/secrets.json` (Linux/macOS), **fuera del repositorio**.

### Opción B — Variables de entorno (servidores / despliegue)

El separador de secciones es doble guion bajo `__`:

```powershell
# PowerShell (sesión actual)
$env:Correo__Usuario = "..."
$env:Correo__Clave = "..."
$env:Correo__RemitenteCorreo = "..."
$env:Semilla__Administrador__Correo = "admin@taller.test"
$env:Semilla__Administrador__Contrasena = "..."
$env:Semilla__Prueba__Contrasena = "..."
```

```bash
# Linux/macOS
export Correo__Clave="..."
```

> Las contraseñas del ejemplo son **ficticias** y cumplen la política (8+ caracteres, mayúscula, minúscula, número y símbolo). Cámbielas por las suyas.

## 2. Servicio de correo real (SMTP)

El sistema usa **MailKit** y envía a un buzón real; no existe modo simulado (si falta configuración, el envío falla y queda registrado en el log).

**Gmail (cuenta de prueba):**
1. Activar la verificación en dos pasos de la cuenta.
2. Crear una *Contraseña de aplicación* (Cuenta de Google → Seguridad → Contraseñas de aplicaciones).
3. Usar esa contraseña de 16 caracteres como `Correo:Clave`. Servidor `smtp.gmail.com`, puerto `587`, `UsarStartTls = true`.

Otros proveedores válidos: Brevo, Mailjet, SendGrid (vía SMTP relay), Outlook/Office 365 (`smtp.office365.com:587`).
**Atención:** Mailtrap *Sandbox* atrapa los correos en un buzón de pruebas y **no** los entrega a un buzón real; para el caso 5 use un SMTP que entregue (p. ej. Mailtrap *Email Sending*, Gmail, Brevo).

## 3. Base de datos y migraciones

Requisitos: SQL Server / LocalDB / SQL Express y `dotnet-ef`:

```bash
dotnet tool install --global dotnet-ef
```

**Ruta recomendada (migraciones):**

```bash
dotnet restore
dotnet ef migrations add Inicial -o Datos/Migraciones
dotnet ef database update
```

Con `"Inicializacion:AplicarMigraciones": true` (valor por defecto) la aplicación también aplica las migraciones pendientes al iniciar. Suba la carpeta `Datos/Migraciones` al repositorio.

**Ruta alternativa (script SQL):** ejecute `Scripts/01_PrepararBaseDatos.sql` y ponga `"Inicializacion:AplicarMigraciones": false`. No mezcle ambas rutas sobre la misma base.

Para SQL Server con usuario/contraseña, no ponga la clave en `appsettings.json`; use:

```bash
dotnet user-secrets set "ConnectionStrings:Conexion" "Server=...;Database=AutenticacionSeguraDB;User Id=...;Password=...;TrustServerCertificate=True"
```

## 4. Cookies: sesión vs. persistente

| Aspecto | Sin «Recordarme» | Con «Recordarme» |
|---|---|---|
| Tipo de cookie | **De sesión** (sin `Expires`) | **Persistente** (con `Expires`) |
| Al cerrar el navegador | Se descarta* | Se conserva |
| Vigencia del ticket | `Seguridad:MinutosCookieSesion` (60 min) | `Seguridad:MinutosCookiePersistente` (10 080 min = 7 días) |
| Renovación | Fija (`SlidingExpiration = false`) | Fija |

\* Algunos navegadores con «continuar donde lo dejó» restauran las cookies de sesión; es comportamiento del navegador, no de la aplicación.

Atributos configurados en `Program.cs`:

- **HttpOnly = true**: JavaScript no puede leer la cookie (mitiga robo por XSS).
- **Secure**: `Always` fuera de Desarrollo (solo viaja por HTTPS); `SameAsRequest` en Desarrollo.
- **SameSite = Lax** (autenticación) y **Strict** (antiforgery): mitiga CSRF.
- Pestañas del mismo perfil comparten la cookie; la ventana de incógnito usa un almacén de cookies separado, por eso exige iniciar sesión.
- Al cambiar contraseña, rol o estado se rota el `SecurityStamp` y `ValidationInterval = 0` invalida las cookies viejas de inmediato.

**Para demostrar el caso 14 rápido:** ponga `Seguridad:MinutosCookiePersistente = 2`, inicie con «Recordarme», cierre y abra el navegador antes y después de 2 minutos, y revise `Application → Cookies` en las DevTools (columna *Expires*).

## 5. Local (`localhost`) vs. despliegue público

| Tema | Local | Público |
|---|---|---|
| URL del enlace de recuperación | `https://localhost:7120/...` (**solo funciona en la máquina donde corre la app**) | `https://su-dominio/...` accesible desde cualquier dispositivo |
| HTTPS | Certificado de desarrollo (`dotnet dev-certs https --trust`) | Certificado real (el hosting lo suele gestionar) |
| Cookies `Secure` | `SameAsRequest` | `Always` |
| Secretos | User Secrets | Variables de entorno del hosting |
| Proxy inverso | No aplica | Con proxy/balanceador active `Despliegue__DetrasDeProxy=true` para que el enlace use el esquema/host públicos |
| Entorno | `Development` | `ASPNETCORE_ENVIRONMENT=Production` |

El enlace se genera con `Request.Scheme` y el host de la petición: si abre la app como `localhost` y abre el correo desde el celular, el enlace **no** funcionará. Para probar en dispositivo distinto, acceda a la app por la IP de su red local o por un túnel/hosting público.

## 6. Controles de seguridad implementados

- Contraseñas con `PasswordHasher` de Identity (PBKDF2 + sal); sin cifrado reversible ni SHA-256 directo.
- Política: 8+ caracteres, mayúscula, minúscula, número, símbolo, 4 caracteres únicos.
- Bloqueo temporal: 5 intentos fallidos → 5 minutos (configurable en `Seguridad`).
- Mensajes de login y de recuperación genéricos (no revelan si el correo existe).
- Antiforgery global en todo POST (`AutoValidateAntiforgeryTokenAttribute` + tag helpers).
- Token de recuperación: Data Protection, vigencia configurable (30 min), ligado al `SecurityStamp` → un solo uso.
- `[Authorize]` en controllers privados y `[Authorize(Roles = "Administrador")]` en `AdminController`; los servicios vuelven a verificar al actor.
- Registro público: el rol `Cliente` se asigna en el servicio; el formulario no tiene campo de rol.
- Protección del último administrador activo (no se puede quitar el rol ni deshabilitar).
- Cabeceras: `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `Cache-Control: no-store`.
