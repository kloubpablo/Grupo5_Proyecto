using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Options;

namespace WebApplicationAPP.Services;

public record SessionState(bool Activa, bool Expirada, long? VenceUtc);

public sealed class SessionLifetime(TimeProvider clock, IOptions<SessionOptions> options)
{
    public const string MarkerCookie = "Yampi.SesionIniciada";
    public const string DeadlineCookie = "Yampi.SesionVence";
    private const string DeadlineKey = "SesionVenceUtc";

    // La identidad y el vencimiento proceden de la sesión del servidor. La cookie distingue una visita nueva de una sesión perdida.
    public SessionState Check(HttpContext context)
    {
        bool identificada = context.Session.GetInt32("IdUsuario").HasValue;
        long? vence = long.TryParse(context.Session.GetString(DeadlineKey), out var valor) ? valor : null;
        bool vencida = identificada && (!vence.HasValue || clock.GetUtcNow().ToUnixTimeMilliseconds() >= vence);
        // Si falta el plazo de una cuenta identificada, se limpia la sesión igual que al superar el límite.
        if (vencida)
        {
            context.Session.Clear();
            context.Response.Cookies.Delete(DeadlineCookie, CookieOptions(context));
        }

        return new SessionState(identificada && !vencida,
            vencida || (!identificada && context.Request.Cookies.ContainsKey(MarkerCookie)),
            identificada && !vencida ? vence : null);
    }

    // El servidor guarda el vencimiento en milisegundos UTC para calcular el tiempo restante con el mismo reloj.
    public void Renew(HttpContext context)
    {
        var vence = clock.GetUtcNow().Add(options.Value.IdleTimeout).ToUnixTimeMilliseconds();
        context.Session.SetString(DeadlineKey, vence.ToString(CultureInfo.InvariantCulture));
    }

    public long RemainingMilliseconds(long? deadline) => deadline.HasValue
        ? Math.Max(0, deadline.Value - clock.GetUtcNow().ToUnixTimeMilliseconds()) : 0;

    // El cierre voluntario termina la sesión y elimina las marcas que activarían el aviso de expiración.
    public void End(HttpContext context)
    {
        context.Session.Clear();
        Acknowledge(context);
    }

    // Al confirmar el aviso basta con retirar las cookies de la sesión anterior.
    public void Acknowledge(HttpContext context)
    {
        context.Response.Cookies.Delete(MarkerCookie, CookieOptions(context));
        context.Response.Cookies.Delete(DeadlineCookie, CookieOptions(context));
    }

    // El ámbito de eliminación debe coincidir con la ruta usada al crear las cookies.
    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        Secure = context.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        Path = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : "/"
    };
}
