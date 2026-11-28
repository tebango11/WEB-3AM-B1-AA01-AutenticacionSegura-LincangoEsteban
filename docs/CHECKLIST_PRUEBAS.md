# Checklist de verificación — 14 casos mínimos (AA01)

Marque cada caso y adjunte evidencia (captura sin token completo ni datos personales).
Requisito previo: aplicación ejecutándose en `https://localhost:7120`, usuarios semilla creados y SMTP configurado.

| N.º | Prueba | Pasos | Resultado esperado | ✔ | Evidencia |
|---|---|---|---|---|---|
| 1 | Registrar Cliente válido | `/Cuenta/Registro` con nombre, correo nuevo y contraseña válida. Verificar en SQL: `SELECT u.Email, r.Name FROM AspNetUsers u JOIN AspNetUserRoles ur ON ur.UserId=u.Id JOIN AspNetRoles r ON r.Id=ur.RoleId` | Usuario creado con rol **Cliente** | ☐ | |
| 2 | Correo duplicado o contraseña inválida | Registrar con un correo ya existente; luego con `abc` | Registro rechazado con mensajes de validación | ☐ | |
| 3 | Login válido y logout | Iniciar sesión con `cliente1@taller.test`; ir a Área personal; pulsar «Cerrar sesión»; intentar `/AreaPersonal` | Entra al área; tras cerrar sesión redirige a Login | ☐ | |
| 4 | Contraseña incorrecta repetida | 5 intentos con clave errónea, luego intentar con la clave correcta | Mensaje genérico en cada intento; tras 5, bloqueo 5 min (incluso con la clave correcta). En `/Admin/Usuarios` aparece «Bloqueo temporal» | ☐ | |
| 5 | Recuperación por correo real | `/Cuenta/OlvideContrasena` con un correo registrado **que sea un buzón real** | Llega el correo con enlace funcional e indicación de vencimiento | ☐ | |
| 6 | Restablecer con token válido | Abrir el enlace, fijar nueva contraseña, iniciar sesión con ella | Cambio exitoso e inicio de sesión correcto | ☐ | |
| 7 | Token inválido, vencido o reutilizado | (a) Reabrir y enviar el mismo enlace ya usado; (b) alterar un carácter del token; (c) con `MinutosVigenciaTokenRecuperacion=1`, esperar 2 min | Mensaje «enlace no válido, ya fue utilizado o expiró» | ☐ | |
| 8 | Cliente entra a URL administrativa | Con un Cliente abrir `/Admin/Usuarios` | Redirige a `/Cuenta/AccesoDenegado` (HTTP 403) | ☐ | |
| 9 | Administrador cambia rol o estado | Con el admin: cambiar `cliente2` a Administrador y luego deshabilitarlo; probar su login | Rol y estado se actualizan; la cuenta deshabilitada no puede entrar (mensaje genérico) | ☐ | |
| 10 | Cliente intenta asignarse Administrador | Con un Cliente: (a) ver que el formulario de perfil no tiene rol; (b) enviar un POST manual a `/Admin/CambiarRol` | Operación rechazada (403 / Acceso denegado); el rol no cambia | ☐ | |
| 11 | Cambio con contraseña actual errónea | `/Perfil/CambiarContrasena` con actual incorrecta | Error «La contraseña actual es incorrecta»; la contraseña no cambia (verificar iniciando sesión con la anterior) | ☐ | |
| 12 | Actualizar página y abrir otra pestaña | Autenticado: F5 y abrir nueva pestaña en `/AreaPersonal` | Se conserva la autenticación | ☐ | |
| 13 | Ventana de incógnito | Abrir `/AreaPersonal` en incógnito | Redirige a Login (no hereda la sesión) | ☐ | |
| 14 | «Recordarme» y cerrar sesión | (a) Login **sin** Recordarme → cookie `AutSegura.Auth` sin Expires; (b) login **con** Recordarme → Expires según config; (c) cerrar sesión y repetir acceso | Persistente respeta la caducidad; tras logout no hay acceso | ☐ | |

## Pruebas adicionales recomendadas (sustentación)

| Prueba | Resultado esperado |
|---|---|
| Quitar el rol Administrador al único administrador activo | Rechazado: «debe existir al menos un administrador activo» |
| Deshabilitar al único administrador / a sí mismo | Rechazado |
| POST sin token antiforgery (p. ej. desde Postman) | HTTP 400 |
| Solicitar recuperación con un correo inexistente | Misma pantalla de confirmación; no se envía correo |
| Inspeccionar `AspNetUsers.PasswordHash` | Hash (`AQAAAAIAAYag...`), nunca texto legible |
