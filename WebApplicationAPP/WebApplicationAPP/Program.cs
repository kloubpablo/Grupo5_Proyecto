using Microsoft.EntityFrameworkCore;
using WebApplicationAPP.Models;
using Microsoft.AspNetCore.Identity;
using WebApplicationAPP.Security;
using WebApplicationAPP.Services;


var builder = WebApplication.CreateBuilder(args);

// GoogleMapsService revisa cada redirección antes de seguirla. El cliente HTTP le entrega cada respuesta intermedia.
builder.Services.AddHttpClient<GoogleMapsService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseCookies = false
});

// El correo usa otro cliente para que el intercambio de credenciales y el envío tengan su propio tiempo de espera.
builder.Services.AddHttpClient<GmailApiEmailSender>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(25);
});

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
// La compilación en tiempo de ejecución permite aplicar cambios a las vistas Razor al solicitarlas.
builder.Services.AddControllersWithViews()
    .AddRazorRuntimeCompilation();

// El reloj y el plazo de inactividad se comparten entre la sesión del servidor y las consultas del navegador.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<SessionLifetime>();

builder.Services.AddSession(options =>
{
    // Si falta el ajuste de inactividad, la sesión vence al cabo de un minuto.
    options.IdleTimeout = TimeSpan.FromMinutes(
        builder.Configuration.GetValue<int>("Session:IdleTimeoutMinutes", 1));
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddDbContext<YampiBarbershopContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("MySqlConnection"),
        new MariaDbServerVersion(new Version(11, 4, 12))));

// Los reintentos se limitan a las lecturas del panel. Las escrituras de citas, atención y pagos
// usan el contexto habitual y controlan sus propias transacciones.
builder.Services.AddKeyedScoped<YampiBarbershopContext>("DashboardLectura", (services, _) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var options = new DbContextOptionsBuilder<YampiBarbershopContext>();
    options.UseMySql(
        configuration.GetConnectionString("MySqlConnection"),
        new MariaDbServerVersion(new Version(11, 4, 12)),
        mysql => mysql.EnableRetryOnFailure(2, TimeSpan.FromSeconds(2), null));
    return new YampiBarbershopContext(options.Options);
});

var app = builder.Build();

// Fuera de desarrollo se presenta una vista de error y se habilita la política de transporte seguro.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

// La página de estado conserva la URL y el código HTTP de la solicitud original.
// Las respuestas que ya incluyen contenido (por ejemplo JSON) se conservan.
app.UseStatusCodePagesWithReExecute("/Home/Estado/{0}");

app.UseRouting();

// La comprobación de vencimiento necesita leer la sesión antes de ejecutar el controlador.
app.UseSession();

app.UseMiddleware<SessionExpirationMiddleware>();

// Tras ejecutar la acción, solo se guarda una navegación HTML exitosa como destino de regreso.
app.Use(async (context, next) =>
{
    await next();

    if (HttpMethods.IsGet(context.Request.Method) &&
        !context.Request.Path.Equals("/Home/EstadoSesion", StringComparison.OrdinalIgnoreCase) &&
        context.Response.StatusCode == StatusCodes.Status200OK &&
        context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true &&
        !string.Equals(context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) &&
        context.Session.GetInt32("IdUsuario").HasValue)
    {
        context.Session.SetString("UltimaVista",
            context.Request.PathBase + context.Request.Path + context.Request.QueryString);
    }
});

app.UseAuthorization();

// La ruta sin controlador ni acción abre la portada pública de la barbería.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=YampiBarberShop}/{action=Index}/{id?}");


app.Run();
