using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Diagnostics;
using System.IO;
using WebApplicationAPP.Models;
using WebApplicationAPP.Services;

namespace WebApplicationAPP.Controllers
{
    public class YampiBarberShopController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly YampiBarbershopContext _context;
        // Las consultas públicas comparten datos con el panel. Las modificaciones exigen una cuenta administrativa vigente.
        private bool EsAdministradorActual()
        {
            int? id = HttpContext.Session.GetInt32("IdUsuario");
            return id.HasValue && _context.Usuarios.AsNoTracking()
                .Any(u => u.IdUsuario == id.Value && u.Estado && !u.ContraTemp &&
                    u.IdRolNavigation.Estado && u.IdRolNavigation.Nombre == "Administrador");
        }


        public YampiBarberShopController(
            ILogger<HomeController> logger,
            IWebHostEnvironment env,
            YampiBarbershopContext context)
        {
            _logger = logger;
            _env = env;
            _context = context;
        }

        // ============================
        // Yampi BarberShop
        // ============================

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            // La portada combina el catálogo y el contacto de la base de datos con las fotografías del servidor.
            var modelo = new InicioPublicoViewModel
            {
                Servicios = await _context.Servicios
                    .AsNoTracking()
                    .OrderBy(s => s.Nombre)
                    .ToListAsync(HttpContext.RequestAborted),

                Contacto = await _context.ObtenerContactoAsync(HttpContext.RequestAborted)
            };

            string carpeta = Path.Combine(_env.WebRootPath, "imagenes", "galeria");

            if (Directory.Exists(carpeta))
            {
                var extensiones = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp", ".gif"
        };

                // Los nombres numéricos se ordenan por su valor para que la imagen 10 aparezca después de la 9.
                modelo.ImagenesGaleria = Directory.EnumerateFiles(carpeta)
                    .Where(ruta => extensiones.Contains(Path.GetExtension(ruta)))
                    .Select(Path.GetFileName)
                    .OfType<string>()
                    .OrderBy(nombre =>
                        int.TryParse(Path.GetFileNameWithoutExtension(nombre), out int numero)
                            ? numero : int.MaxValue)
                    .ThenBy(nombre => nombre, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            return View(modelo);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }

        // ============================
        // Galeria
        // ============================


        // ============================
        // Galeria publica
        // ============================

        public IActionResult Galeria()
        {
            string carpeta = Path.Combine(
                _env.WebRootPath,
                "imagenes",
                "galeria"
            );

            var imagenes = new List<string>();

            // Si aún no se ha creado la carpeta, la galería puede mostrar su estado vacío.
            if (Directory.Exists(carpeta))
            {
                string[] extensionesPermitidas =
                {
            ".jpg",
            ".jpeg",
            ".png",
            ".webp",
            ".gif"
        };

                // Se filtran las extensiones antes de ordenar los archivos que se ofrecen al visitante.
                imagenes = Directory.GetFiles(carpeta)
                    .Where(archivo =>
                        extensionesPermitidas.Contains(
                            Path.GetExtension(archivo).ToLowerInvariant()
                        )
                    )
                    .Select(Path.GetFileName)
                    .OfType<string>()
                    .OrderBy(nombre =>
                    {
                        string nombreSinExtension =
                            Path.GetFileNameWithoutExtension(nombre);

                        return int.TryParse(
                            nombreSinExtension,
                            out int numero
                        )
                            ? numero
                            : int.MaxValue;
                    })
                    .ThenBy(nombre => nombre)
                    .ToList();
            }

            // La vista construye las URL públicas a partir de los nombres de archivo.
            return View(imagenes);
        }

        // ============================
        // Nosotros
        // ============================

        public IActionResult Nosotros()
        {
            return View();
        }

        // ============================
        // Servicio
        // ============================

        public IActionResult Servicios()
        {
            var servicios = _context.Servicios.ToList();
            return View(servicios);
        }
        // ============================
        // Eliminar Servicio
        // ============================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarServicio(int id)
        {
            if (!EsAdministradorActual()) return StatusCode(403);

            try
            {
                // La cantidad de filas afectadas permite avisar si otro administrador ya eliminó el servicio.
                var eliminados = _context.Servicios.Where(s => s.Id == id).ExecuteDelete();
                if (eliminados == 0)
                    TempData["Error"] = "El servicio ya no está disponible.";
                else
                    TempData["Mensaje"] = "Servicio eliminado correctamente.";
            }
            catch (DbException ex)
            {
                _logger.LogError(ex, "No se pudo eliminar el servicio {ServicioId}.", id);
                TempData["Error"] = "No se pudo eliminar el servicio.";
            }

            return RedirectToAction(nameof(ControlServicio));
        }

        // ============================
        // Editar Servicio
        // ============================

        [HttpGet]
        public IActionResult EditarServicio(int id)
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            var servicio = _context.Servicios
                .FirstOrDefault(s => s.Id == id);

            if (servicio == null)
            {
                return RedirectToAction(nameof(ControlServicio));
            }

            return View(servicio);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EditarServicio(
            int id,
            string nombre,
            decimal precio,
            string descripcion)
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            // Se cargan los datos actuales para modificar solo los campos editables del servicio.
            var servicio = _context.Servicios
                .FirstOrDefault(s => s.Id == id);

            if (servicio != null)
            {
                servicio.Nombre = nombre;
                servicio.Precio = precio;
                servicio.Descripcion = descripcion;

                _context.SaveChanges();
            }

            return RedirectToAction(nameof(ControlServicio));
        }
        // ============================
        // Agregar Servicio
        // ============================
        [HttpGet]
        public IActionResult AgregarServicio()
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult AgregarServicio(
            string nombre,
            decimal precio,
            string descripcion)
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            // El alta vuelve al formulario si faltan datos necesarios para publicar el servicio.
            if (string.IsNullOrEmpty(nombre) ||
                precio <= 0 ||
                string.IsNullOrEmpty(descripcion))
            {
                ViewBag.Error = "Todos los campos son obligatorios y el precio debe ser mayor a cero.";
                return View();
            }

            Servicio servicio = new Servicio();

            servicio.Nombre = nombre;
            servicio.Precio = precio;
            servicio.Descripcion = descripcion;

            _context.Servicios.Add(servicio);
            _context.SaveChanges();

            return RedirectToAction(nameof(ControlServicio));
        }
        // ============================
        // Control Servicio
        // ============================

        public IActionResult ControlServicio()
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            var servicios = _context.Servicios.ToList();
            return View(servicios);
        }

        // ============================
        // Contactenos
        // ============================

        public async Task<IActionResult> Contactenos()
        {
            // La portada, el pie de página y esta vista comparten el mismo registro de contacto.
            return View(await _context.ObtenerContactoAsync(HttpContext.RequestAborted));
        }

        // ============================
        // Control Contacto
        // ============================

        public async Task<IActionResult> ControlContacto()
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            return View(await _context.ObtenerContactoAsync(HttpContext.RequestAborted));
        }

        // ============================
        // Editar Contacto
        // ============================

        [HttpGet]
        public IActionResult EditarContacto(int id)
        {
            if (!EsAdministradorActual()) return StatusCode(403);


            var contacto = _context.Contactos.FirstOrDefault(c => c.Id == id);

            if (contacto == null)
            {
                return RedirectToAction(nameof(ControlContacto));
            }

            return View(contacto);
        }


        // ============================
        // Control Galeria
        // ============================
        public IActionResult ControlGaleria()
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            string ruta = Path.Combine(
                _env.WebRootPath,
                "imagenes",
                "galeria");

            // El panel enumera los archivos de la galería para reflejar las altas y bajas del servidor.
            var imagenes = Directory
                .GetFiles(ruta)
                .Select(Path.GetFileName)
                .ToList();

            return View(imagenes);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarContacto(
            [FromForm] Contacto datos, [FromServices] GoogleMapsService mapas)
        {
            if (!EsAdministradorActual()) return StatusCode(403);

            var token = HttpContext.RequestAborted;
            var contacto = await _context.ObtenerContactoAsync(token);
            // Se comprueba que el formulario corresponda al contacto que sigue vigente al guardar.
            if (datos.Id != contacto.Id)
            {
                TempData["Error"] = "El contacto cambió. Vuelve a abrir la edición.";
                return RedirectToAction(nameof(ControlContacto));
            }

            // Solo se resuelven enlaces nuevos o modificados para evitar una consulta de red en cada edición.
            var enlace = datos.Ubicacion?.Trim();
            if (!string.IsNullOrEmpty(enlace) && enlace != contacto.Ubicacion)
            {
                enlace = await mapas.ConvertirAsync(enlace, token);
                if (enlace == null)
                    ModelState.AddModelError(nameof(datos.Ubicacion),
                        "No se pudo abrir la ubicación. Revisa el enlace de Google Maps o pega la URL de inserción.");
            }

            // Ante un error de validación se devuelven los valores enviados para que se puedan corregir.
            if (!ModelState.IsValid)
                return View(nameof(ControlContacto), datos);

            contacto.Direccion = datos.Direccion;
            contacto.Telefonos = datos.Telefonos;
            contacto.Correo = datos.Correo;
            contacto.Horarios = datos.Horarios;
            contacto.Whatsapp = datos.Whatsapp;
            contacto.Instagram = datos.Instagram;
            contacto.Facebook = datos.Facebook;
            contacto.Tiktok = datos.Tiktok;
            contacto.Ubicacion = enlace;

            // Un contacto con ID cero procede de los valores predeterminados y aún necesita insertarse.
            if (contacto.Id == 0)
                _context.Contactos.Add(contacto);

            await _context.SaveChangesAsync(token);
            TempData["Mensaje"] = "Información de contacto actualizada correctamente.";
            return RedirectToAction(nameof(ControlContacto));
        }

        // ============================
        // Agregar imagen
        // ============================

        [HttpGet]
        public IActionResult AgregarImagen()
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarImagen(IFormFile archivo)
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            if (archivo != null)
            {
                string ext = Path.GetExtension(archivo.FileName);
                if (archivo.Length == 0 || archivo.Length > 5 * 1024 * 1024 ||
                    !(ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) ||
                      ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase)) ||
                    archivo.ContentType != "image/jpeg")
                    return BadRequest("Solo se aceptan imagenes JPEG de hasta 5 MB.");

                using (var entrada = archivo.OpenReadStream())
                {
                    byte[] encabezado = new byte[3];
                    // Además de la extensión y el tipo declarado, se comprueban los primeros bytes del JPEG.
                    if (await entrada.ReadAsync(encabezado, 0, 3) != 3 ||
                        encabezado[0] != 0xFF || encabezado[1] != 0xD8 || encabezado[2] != 0xFF)
                        return BadRequest("El archivo no contiene una imagen JPEG valida.");
                }

                string carpeta = Path.Combine(
                    _env.WebRootPath,
                    "imagenes",
                    "galeria");

                // El siguiente número se obtiene del mayor nombre existente para conservar el orden de la galería.
                var numeros = Directory.GetFiles(carpeta)
                    .Select(x => Path.GetFileNameWithoutExtension(x))
                    .Where(x => int.TryParse(x, out _))
                    .Select(int.Parse)
                    .ToList();

                int siguienteNumero = numeros.Any()
                    ? numeros.Max() + 1
                    : 1;

                string extension = Path.GetExtension(archivo.FileName);

                string nombreArchivo = $"{siguienteNumero}{extension}";

                string rutaCompleta = Path.Combine(
                    carpeta,
                    nombreArchivo);

                using (var stream = new FileStream(
                    rutaCompleta,
                    FileMode.Create))
                {
                    await archivo.CopyToAsync(stream);
                }
            }

            return RedirectToAction(nameof(ControlGaleria));
        }

        // ============================
        // Eliminar Imagen
        // ============================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult EliminarImagen(string nombre)
        {
            if (!EsAdministradorActual()) return StatusCode(403);
            // Antes de construir la ruta se exige un nombre de archivo simple con una extensión admitida.
            if (string.IsNullOrWhiteSpace(nombre) ||
                nombre != Path.GetFileName(nombre) ||
                !(nombre.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase) ||
                  nombre.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase)))
                return BadRequest("Nombre de imagen invalido.");

            string ruta = Path.Combine(
                _env.WebRootPath,
                "imagenes",
                "galeria",
                nombre);

            if (System.IO.File.Exists(ruta))
            {
                System.IO.File.Delete(ruta);
            }

            return RedirectToAction(nameof(ControlGaleria));
        }
    }
}
