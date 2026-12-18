using Microsoft.AspNetCore.Mvc;
using WebApplicationAPP.Models;
using WebApplicationAPP.Helpers;
using Microsoft.EntityFrameworkCore;


namespace WebApplicationAPP.Controllers
{
    public class ReportesController : Controller
    {
        private readonly YampiBarbershopContext _context;
        // Los reportes muestran totales del negocio. Se comprueba el rol vigente en la base de datos.
        private bool EsAdministradorActual()
        {
            int? id = HttpContext.Session.GetInt32("IdUsuario");
            return id.HasValue && _context.Usuarios.AsNoTracking()
                .Any(u => u.IdUsuario == id.Value && u.Estado && !u.ContraTemp &&
                    u.IdRolNavigation.Estado && u.IdRolNavigation.Nombre == "Administrador");
        }


        public ReportesController(YampiBarbershopContext context)
        {
            _context = context;
        }

        private bool TienePermiso(string permiso) => EsAdministradorActual();

        // El informe interactivo recibe los datos de una vez para recalcular los filtros en el navegador.

        public IActionResult Index()
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            // Los pagos incluyen al cliente para mostrar el detalle y agrupar los ingresos.

            var pagos = _context.Pagos
                .Include(p => p.IdClienteNavigation)
                .AsNoTracking()
                .OrderByDescending(p => p.Fecha)
                .ToList();

            // Cada fecha representa una cita. Se conservan las repeticiones para contar varias citas el mismo día.
            // El formato ISO permite comparar las fechas sin depender de la configuración regional del navegador.

            var fechasCitas = _context.Citas
                .AsNoTracking()
                .Select(c => c.Fecha)
                .ToList()
                .Select(fecha => fecha.ToString("yyyy-MM-dd"))
                .ToList();

            ViewBag.FechasCitas = fechasCitas;

            return View(pagos);
        }


        // La primera visita presenta el selector sin consultar los movimientos de una fecha.
        public IActionResult PorFecha()
        {
            if (!TienePermiso("Reportes/Index"))
                return StatusCode(403);

            return View();
        }

        // Las citas y los pagos se cuentan por separado porque una reserva puede existir sin cobro.
        [HttpPost]
        public IActionResult PorFecha(DateOnly fecha)
        {
            if (!TienePermiso("Reportes/Index"))
                return StatusCode(403);

            decimal total = _context.Pagos
                .Where(p => p.Fecha == fecha)
                .Sum(p => (decimal?)p.Monto) ?? 0;

            int citas = _context.Citas
                .Count(c => c.Fecha == fecha);

            var pagos = _context.Pagos
                .Where(p => p.Fecha == fecha)
                .OrderByDescending(p => p.IdPago)
                .ToList();

            ViewBag.Fecha = fecha;
            ViewBag.Total = total;
            ViewBag.Citas = citas;
            ViewBag.Pagos = pagos;

            return View();
        }


        // La vista de la base de datos calcula la frecuencia y aquí se ordenan los resultados.
        public IActionResult ClientesFrecuentes()
        {
            if (!TienePermiso("Reportes/Index"))
                return StatusCode(403);

            var clientes = _context.VwClientesFrecuentes
                .OrderByDescending(c => c.TotalCitas)
                .ToList();

            return View(clientes);
        }

    }
}