using Microsoft.AspNetCore.WebUtilities;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace WebApplicationAPP.Services;

public sealed class GoogleMapsService(HttpClient cliente)
{
    // Los enlaces admitidos usan HTTPS en el puerto predeterminado y carecen de credenciales en la URL.
    private static bool EsEnlaceSeguro(Uri url) =>
        url.Scheme == Uri.UriSchemeHttps && url.IsDefaultPort && url.UserInfo.Length == 0;

    private static bool EsCorto(Uri url) =>
        url.Host == "maps.app.goo.gl" ||
        (url.Host == "goo.gl" && url.AbsolutePath.StartsWith("/maps/"));

    private static bool EsMapa(Uri url) =>
        (url.Host is "google.com" or "www.google.com" or "maps.google.com"
            or "google.co.cr" or "www.google.co.cr" or "maps.google.co.cr") &&
        (url.AbsolutePath == "/maps" || url.AbsolutePath.StartsWith("/maps/") ||
            (url.Host.StartsWith("maps.") && url.AbsolutePath == "/"));

    public async Task<string?> ConvertirAsync(string enlace, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(enlace, UriKind.Absolute, out var url) || !EsEnlaceSeguro(url))
            return null;

        try
        {
            // Validar cada salto antes de hacer otra solicitud. Al llegar al mapa basta su URL.
            // El límite de cinco saltos evita seguir indefinidamente cadenas de enlaces cortos.
            for (int i = 0; i < 5 && EsCorto(url); i++)
            {
                using var respuesta = await cliente.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if ((int)respuesta.StatusCode is < 300 or >= 400 ||
                    respuesta.Headers.Location is not Uri destino ||
                    !Uri.TryCreate(url, destino, out url) || !EsEnlaceSeguro(url))
                    return null;
            }
        }
        catch (HttpRequestException) { return null; }
        // Un tiempo de espera deja el mapa sin resolver. La cancelación de la solicitud se propaga al controlador.
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return null; }

        return ParaInsertar(url.AbsoluteUri);
    }

    // Las vistas pueden validar enlaces ya guardados sin realizar otra solicitud HTTP.
    public static string? ParaInsertar(string? enlace)
    {
        if (!Uri.TryCreate(enlace, UriKind.Absolute, out var url) || !EsEnlaceSeguro(url) || !EsMapa(url))
            return null;

        if (url.AbsolutePath == "/maps/embed" || url.AbsolutePath.StartsWith("/maps/embed/"))
            return url.AbsoluteUri;

        // Se prefieren las coordenadas del lugar a las del centro del mapa, que pueden señalar puntos distintos.
        var parametros = QueryHelpers.ParseQuery(url.Query);
        var ruta = WebUtility.UrlDecode(url.AbsolutePath);
        var lugar = Regex.Match(ruta, @"!3d(-?\d+(?:\.\d+)?)!4d(-?\d+(?:\.\d+)?)");
        string? consulta = null;
        if (lugar.Success)
            consulta = $"{lugar.Groups[1].Value},{lugar.Groups[2].Value}";
        else if (parametros.TryGetValue("q", out var q) || parametros.TryGetValue("query", out q))
            consulta = q.FirstOrDefault();
        else if (ruta.StartsWith("/maps/search/"))
            consulta = ruta["/maps/search/".Length..].Split('/')[0];
        else
        {
            var centro = Regex.Match(ruta, @"@(-?\d+(?:\.\d+)?,-?\d+(?:\.\d+)?)");
            if (centro.Success)
                consulta = centro.Groups[1].Value;
            else if (ruta.StartsWith("/maps/place/"))
                consulta = ruta["/maps/place/".Length..].Split('/')[0];
        }

        if (string.IsNullOrWhiteSpace(consulta)) return null;
        consulta = consulta.Trim();
        // Las coordenadas usan punto decimal en la URL, independientemente de la cultura del servidor.
        var coordenadas = Regex.Match(consulta, @"^(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)$");
        if (coordenadas.Success)
        {
            var lat = coordenadas.Groups[1].Value;
            var lng = coordenadas.Groups[2].Value;
            if (!double.TryParse(lat, CultureInfo.InvariantCulture, out var latitud) || Math.Abs(latitud) > 90 ||
                !double.TryParse(lng, CultureInfo.InvariantCulture, out var longitud) || Math.Abs(longitud) > 180)
                return null;
            consulta = $"{lat},{lng}";
        }

        return "https://www.google.com/maps?q=" + Uri.EscapeDataString(consulta) + "&output=embed";
    }
}
