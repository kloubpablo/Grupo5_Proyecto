namespace WebApplicationAPP.Services;

public sealed class SessionExpirationMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, SessionLifetime lifetime)
    {
        await context.Session.LoadAsync(context.RequestAborted);
        var state = lifetime.Check(context);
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
        bool statusRequest = context.Request.Path.Equals("/Home/EstadoSesion", StringComparison.OrdinalIgnoreCase);
        bool expiredPage = context.Request.Path.Equals("/Home/Estado/401", StringComparison.OrdinalIgnoreCase);
        bool logout = context.Request.Path.Equals("/Seguridad/Logout", StringComparison.OrdinalIgnoreCase);
        bool securityPost = HttpMethods.IsPost(context.Request.Method) && context.Request.Path.StartsWithSegments("/Seguridad", StringComparison.OrdinalIgnoreCase);
        bool acknowledged = context.Request.Query["sesionFinalizada"] == "true" &&
            new[] { "/", "/Seguridad", "/Seguridad/Index", "/YampiBarberShop", "/YampiBarberShop/Index" }
                .Contains(context.Request.Path.Value, StringComparer.OrdinalIgnoreCase);

        if (state.Expirada && !statusRequest && !logout && !securityPost)
        {
            if (acknowledged || expiredPage)
            {
                lifetime.Acknowledge(context);
            }
            else
            {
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

        // Consultar el estado no renueva el plazo. Las otras solicitudes si lo hacen.
        if (state.Activa && !statusRequest && !expiredPage && !logout)
            lifetime.Renew(context);

        await next(context);
    }
}
