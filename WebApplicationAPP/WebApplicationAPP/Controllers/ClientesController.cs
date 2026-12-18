using Microsoft.AspNetCore.Mvc;
using WebApplicationAPP.Models;
using WebApplicationAPP.Helpers;
using Microsoft.EntityFrameworkCore;

namespace WebApplicationAPP.Controllers
{
    public class ClientesController : Controller
    {
        private readonly YampiBarbershopContext _context;

        public ClientesController(YampiBarbershopContext context)
        {
            _context = context;
        }

        // Comprueba el estado actual de la cuenta y del rol antes de permitir el acceso al directorio.
        private bool TienePermiso(string permiso)
        {
            int? id = HttpContext.Session.GetInt32("IdUsuario");
            if (!id.HasValue) return false;
            var usuario = _context.Usuarios.AsNoTracking()
                .Include(u => u.IdRolNavigation)
                .FirstOrDefault(u => u.IdUsuario == id.Value && u.Estado && !u.ContraTemp && u.IdRolNavigation.Estado);
            if (usuario == null || usuario.IdRolNavigation.Nombre == "Cliente") return false;
            return PermisosHelper.TienePermiso(_context, usuario, permiso);
        }

        // Ver el directorio, crear clientes y editarlos son permisos independientes.
        public IActionResult Index(string buscar)
        {
            if (!TienePermiso("Clientes/Index"))
                return StatusCode(403);

            ViewBag.PuedeCrear = TienePermiso("Clientes/Crear");
            ViewBag.PuedeEditar = TienePermiso("Clientes/Editar");
            var clientes = _context.Clientes.AsQueryable();

            // El filtro se incorpora a la consulta SQL antes de cargar los resultados.
            if (!string.IsNullOrWhiteSpace(buscar))
            {
                clientes = clientes.Where(c =>
                    c.Nombre.Contains(buscar) ||
                    c.Telefono.Contains(buscar));
            }

            return View(clientes.ToList());
        }

        // El acceso directo al formulario requiere el mismo permiso que el envío.
        public IActionResult Crear()
        {
            if (!TienePermiso("Clientes/Crear"))
                return StatusCode(403);

            return View();
        }

        // Al registrar desde el directorio, el nombre determina si ya existe un cliente.
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(string nombre, string telefono)
        {
            if (!TienePermiso("Clientes/Crear"))
                return StatusCode(403);

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(telefono))
            {
                ViewBag.Error = "Debe completar todos los campos";
                return View();
            }

            bool existe = _context.Clientes
                .Any(c => c.Nombre == nombre);

            if (existe)
            {
                ViewBag.Error = "El cliente ya existe";
                return View();
            }

            var cliente = new Cliente
            {
                Nombre = nombre,
                Telefono = telefono,
                FechaRegistro = DateTime.Now
            };

            _context.Clientes.Add(cliente);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        // Si el cliente ya no existe, se regresa al listado para evitar un formulario sin datos.
        public IActionResult Editar(int id)
        {
            if (!TienePermiso("Clientes/Editar"))
                return StatusCode(403);

            var cliente = _context.Clientes
                .FirstOrDefault(c => c.IdCliente == id);

            if (cliente == null)
                return RedirectToAction("Index");

            return View(cliente);
        }

        // Se recupera el registro por ID y solo se modifican el nombre y el teléfono.
        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(int id, string nombre, string telefono)
        {
            if (!TienePermiso("Clientes/Editar"))
                return StatusCode(403);

            var cliente = _context.Clientes
                .FirstOrDefault(c => c.IdCliente == id);

            if (cliente != null)
            {
                cliente.Nombre = nombre;
                cliente.Telefono = telefono;

                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }
    }
}