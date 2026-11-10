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

    public SessionState Check(HttpContext context)
    {
        bool identificada = context.Session.GetInt32("IdUsuario").HasValue;
        long? vence = long.TryParse(context.Session.GetString(DeadlineKey), out var valor) ? valor : null;
        bool vencida = identificada && (!vence.HasValue || clock.GetUtcNow().ToUnixTimeMilliseconds() >= vence);
        if (vencida)
        {
            context.Session.Clear();
            context.Response.Cookies.Delete(DeadlineCookie, CookieOptions(context));
        }

        return new SessionState(identificada && !vencida,
            vencida || (!identificada && context.Request.Cookies.ContainsKey(MarkerCookie)),
            identificada && !vencida ? vence : null);
    }

    public void Renew(HttpContext context)
    {
        var vence = clock.GetUtcNow().Add(options.Value.IdleTimeout).ToUnixTimeMilliseconds();
        context.Session.SetString(DeadlineKey, vence.ToString(CultureInfo.InvariantCulture));
    }

    public long RemainingMilliseconds(long? deadline) => deadline.HasValue
        ? Math.Max(0, deadline.Value - clock.GetUtcNow().ToUnixTimeMilliseconds()) : 0;

    public void End(HttpContext context)
    {
        context.Session.Clear();
        Acknowledge(context);
    }

    public void Acknowledge(HttpContext context)
    {
        context.Response.Cookies.Delete(MarkerCookie, CookieOptions(context));
        context.Response.Cookies.Delete(DeadlineCookie, CookieOptions(context));
    }

    private static CookieOptions CookieOptions(HttpContext context) => new()
    {
        Secure = context.Request.IsHttps,
        SameSite = SameSiteMode.Lax,
        IsEssential = true,
        Path = context.Request.PathBase.HasValue ? context.Request.PathBase.Value : "/"
    };
}
