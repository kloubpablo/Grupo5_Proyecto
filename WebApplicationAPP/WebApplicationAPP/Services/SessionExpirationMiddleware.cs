namespace WebApplicationAPP.Services;

public sealed class SessionExpirationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, SessionLifetime lifetime)
    {
        await context.Session.LoadAsync(context.RequestAborted);
        var state = lifetime.Check(context);
        // Las páginas asociadas a una sesión no deben quedar disponibles en la caché después de cerrar sesión.
        if (state.Activa || state.Expirada)
        {
            context.Response.OnStarting(() =>
            {
                context.Response.Headers.CacheControl = "no-store, no-cache, max-age=0";
                context.Response.Headers.Pragma = "no-cache";
                context.Response.Headers.Expires = "0";
                return Task.CompletedTask;
            });
        }
        // Las rutas de estado y autenticación necesitan poder responder aunque la sesión anterior haya vencido.
        bool statusRequest = context.Request.Path.Equals("/Home/EstadoSesion", StringComparison.OrdinalIgnoreCase);
        bool expiredPage = context.Request.Path.Equals("/Home/Estado/401", StringComparison.OrdinalIgnoreCase);
        bool logout = context.Request.Path.Equals("/Seguridad/Logout", StringComparison.OrdinalIgnoreCase);
        bool securityPost = HttpMethods.IsPost(context.Request.Method) && context.Request.Path.StartsWithSegments("/Seguridad", StringComparison.OrdinalIgnoreCase);
        bool acknowledged = context.Request.Query["sesionFinalizada"] == "true" &&
            new[] { "/", "/Seguridad", "/Seguridad/Index", "/YampiBarberShop", "/YampiBarberShop/Index" }
                .Contains(context.Request.Path.Value, StringComparer.OrdinalIgnoreCase);

        if (state.Expirada && !statusRequest && !logout && !securityPost)
        {
            // Al reconocer el aviso se borran las marcas para evitar un ciclo de redirecciones.
            if (acknowledged || expiredPage)
            {
                lifetime.Acknowledge(context);
            }
            else
            {
                // Una navegación abre la vista de expiración. Las llamadas de scripts reciben un 401 con datos JSON.
                bool navigation = HttpMethods.IsGet(context.Request.Method) &&
                    context.Request.Headers.Accept.ToString().Contains("text/html", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
                if (navigation)
                    context.Response.Redirect(context.Request.PathBase + "/Home/Estado/401");
                else
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new { sesionExpirada = true, mensaje = "Tu sesión ha expirado. Inicia sesión otra vez." });
                }
                return;
            }
        }

        // La consulta periódica del navegador debe poder observar la inactividad sin reiniciar el plazo.
        if (state.Activa && !statusRequest && !expiredPage && !logout)
            lifetime.Renew(context);

        await next(context);
    }
}
