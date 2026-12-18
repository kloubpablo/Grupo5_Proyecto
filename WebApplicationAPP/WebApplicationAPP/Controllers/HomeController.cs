using Microsoft.AspNetCore.Mvc;
using WebApplicationAPP.Models;
using WebApplicationAPP.Services;

namespace WebApplicationAPP.Controllers
{
    public class HomeController : Controller
    {
        // Conserva la ruta de inicio anterior y delega la selección del panel en Dashboard.
        public IActionResult Index()
        {
            return RedirectToAction("Index", "Dashboard");
        }

        // Privacidad
        public IActionResult Privacy()
        {
            return View();
        }

        // El navegador consulta el tiempo restante sin prolongar la sesión.
        [HttpGet]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult EstadoSesion([FromServices] SessionLifetime lifetime)
        {
            var state = lifetime.Check(HttpContext);
            return Json(new
            {
                activa = state.Activa,
                restanteMs = lifetime.RemainingMilliseconds(state.VenceUtc)
            });
        }

        [Route("Home/Estado/{statusCode:int}")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Estado(int statusCode, [FromServices] SessionLifetime lifetime)
        {
            if (statusCode < 400 || statusCode > 599)
                statusCode = StatusCodes.Status404NotFound;

            // El enlace de regreso admite solo rutas locales. Si falta la última vista, se usa la portada.
            var ultimaVista = HttpContext.Session.GetString("UltimaVista");
            ViewData["UrlRegreso"] = Url.IsLocalUrl(ultimaVista)
                ? ultimaVista
                : Url.Action("Index", "YampiBarberShop");
            // Una pestaña puede conservar el aviso de expiración después de que otra haya iniciado sesión.
            if (statusCode == 401 && lifetime.Check(HttpContext).Activa)
                return LocalRedirect(ViewData["UrlRegreso"]?.ToString() ?? "/");

            Response.StatusCode = statusCode;
            return View("Estado", statusCode);
        }

        // El identificador permite localizar la solicitud en los registros del servidor.
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = HttpContext.TraceIdentifier
            });
        }
    }
}
