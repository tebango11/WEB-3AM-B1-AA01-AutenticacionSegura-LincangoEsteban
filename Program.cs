using AutenticacionSegura.Datos.Contexto;
using AutenticacionSegura.Datos.Entidades;
using AutenticacionSegura.Datos.Repositorios;
using AutenticacionSegura.Datos.Semillas;
using AutenticacionSegura.Infraestructura.Correo;
using AutenticacionSegura.Negocio.Identidad;
using AutenticacionSegura.Negocio.Interfaces;
using AutenticacionSegura.Negocio.Servicios;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var esDesarrollo = builder.Environment.IsDevelopment();
// Secure: en desarrollo acepta HTTP solo por comodidad; en producción SIEMPRE exige HTTPS.
var politicaSecure = esDesarrollo ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
var detrasDeProxy = config.GetValue<bool>("Despliegue:DetrasDeProxy");

// ───────────── Capa de Datos ─────────────
var cadenaConexion = config.GetConnectionString("Conexion")
    ?? throw new InvalidOperationException("Falta la cadena de conexión 'ConnectionStrings:Conexion'.");
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlServer(cadenaConexion));
builder.Services.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();

// ───────────── Seguridad transversal: ASP.NET Core Identity ─────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        o.User.RequireUniqueEmail = true;

        // Política de contraseña razonable
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireLowercase = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = true;
        o.Password.RequiredUniqueChars = 4;

        // Bloqueo temporal por intentos fallidos
        o.Lockout.AllowedForNewUsers = true;
        o.Lockout.MaxFailedAccessAttempts = config.GetValue("Seguridad:IntentosFallidosMaximos", 5);
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(config.GetValue("Seguridad:MinutosBloqueo", 5));

        o.SignIn.RequireConfirmedEmail = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<DescriptorErroresEs>()
    .AddDefaultTokenProviders();

// Vigencia del token de recuperación (el token queda ligado al SecurityStamp: al usarse deja de ser válido)
builder.Services.Configure<DataProtectionTokenProviderOptions>(o =>
    o.TokenLifespan = TimeSpan.FromMinutes(config.GetValue("Seguridad:MinutosVigenciaTokenRecuperacion", 30)));

// Un cambio de rol, deshabilitación o de contraseña invalida las cookies existentes de inmediato
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);

var minutosSesion = config.GetValue("Seguridad:MinutosCookieSesion", 60);
var minutosPersistente = config.GetValue("Seguridad:MinutosCookiePersistente", 10080);

builder.Services.ConfigureApplicationCookie(o =>
{
    o.Cookie.Name = "AutSegura.Auth";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Lax;
    o.Cookie.SecurePolicy = politicaSecure;
    o.LoginPath = "/Cuenta/Login";
    o.LogoutPath = "/Cuenta/Logout";
    o.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    o.SlidingExpiration = false; // caducidad fija y verificable

    // «Recordarme» => cookie PERSISTENTE (con Expires). Sin marcar => cookie de SESIÓN (se descarta al cerrar el navegador).
    o.Events.OnSigningIn = contexto =>
    {
        var vigencia = contexto.Properties.IsPersistent
            ? TimeSpan.FromMinutes(minutosPersistente)
            : TimeSpan.FromMinutes(minutosSesion);
        contexto.Properties.ExpiresUtc = DateTimeOffset.UtcNow.Add(vigencia);
        return Task.CompletedTask;
    };
});

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "AutSegura.Antiforgery";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = politicaSecure;
});

if (detrasDeProxy)
{
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
        o.KnownNetworks.Clear();
        o.KnownProxies.Clear();
    });
}

// ───────────── Infraestructura de correo (SMTP real) ─────────────
builder.Services.Configure<OpcionesCorreo>(config.GetSection(OpcionesCorreo.Seccion));
builder.Services.AddTransient<IEmailService, ServicioCorreoSmtp>();

// ───────────── Capa de Negocio ─────────────
builder.Services.AddScoped<IServicioAutenticacion, ServicioAutenticacion>();
builder.Services.AddScoped<IServicioRecuperacion, ServicioRecuperacion>();
builder.Services.AddScoped<IServicioPerfil, ServicioPerfil>();
builder.Services.AddScoped<IServicioAdministracion, ServicioAdministracion>();

// ───────────── Capa de Presentación ─────────────
builder.Services.AddControllersWithViews(o =>
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute())); // antiforgery en todo POST

var app = builder.Build();

if (detrasDeProxy) app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.Use(async (contexto, siguiente) =>
{
    contexto.Response.Headers["X-Content-Type-Options"] = "nosniff";
    contexto.Response.Headers["X-Frame-Options"] = "DENY";
    contexto.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    // Evita que el botón «Atrás» muestre páginas privadas tras cerrar sesión
    contexto.Response.Headers["Cache-Control"] = "no-store, no-cache";
    await siguiente();
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Inicialización controlada (roles, administrador inicial y usuarios ficticios)
using (var alcance = app.Services.CreateScope())
{
    await InicializadorDatos.EjecutarAsync(alcance.ServiceProvider);
}

app.Run();
