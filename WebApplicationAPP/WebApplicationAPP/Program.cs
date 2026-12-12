using Microsoft.EntityFrameworkCore;
using WebApplicationAPP.Models;
using Microsoft.AspNetCore.Identity;
using WebApplicationAPP.Security;
using WebApplicationAPP.Services;


var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpClient<GoogleMapsService>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false,
    UseCookies = false
});

builder.Services.AddHttpClient<GmailApiEmailSender>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(25);
});

builder.Services.AddScoped<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
// MVC
builder.Services.AddControllersWithViews()
    .AddRazorRuntimeCompilation();

// SESIONES
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddScoped<SessionLifetime>();

builder.Services.AddSession(options =>
{
    // Un minuto de inactividad para pruebas; ajustar Session:IdleTimeoutMinutes.
    options.IdleTimeout = TimeSpan.FromMinutes(
        builder.Configuration.GetValue<int>("Session:IdleTimeoutMinutes", 1));
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddDbContext<YampiBarbershopContext>(options =>
    options.UseMySql(
        builder.Configuration.GetConnectionString("MySqlConnection"),
        new MariaDbServerVersion(new Version(11, 4, 12))));

// El Dashboard solo lee datos. Sus reintentos no afectan las transacciones
// explicitas de citas, atencion o pagos que utilizan el contexto habitual.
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

// ERRORES
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

// Mostrar una vista conservando la URL y el codigo HTTP original.
// Las respuestas que ya incluyen contenido (por ejemplo JSON) se conservan.
app.UseStatusCodePagesWithReExecute("/Home/Estado/{0}");

app.UseRouting();

app.UseSession();

app.UseMiddleware<SessionExpirationMiddleware>();

// Guardar la ultima vista correcta para volver desde una URL sin acceso.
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=YampiBarberShop}/{action=Index}/{id?}");


app.Run();
