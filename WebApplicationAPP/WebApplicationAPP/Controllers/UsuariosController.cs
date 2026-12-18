
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using WebApplicationAPP.Models;

namespace WebApplicationAPP.Controllers
{
    public class UsuariosController : Controller
    {
        private const int MaximoBytesFoto = 2 * 1024 * 1024;
        private const int LadoFoto = 320;

        private readonly YampiBarbershopContext _context;
        private readonly IPasswordHasher<Usuario> _hasher;

        public UsuariosController(YampiBarbershopContext context, IPasswordHasher<Usuario> hasher)
        {
            _context = context;
            _hasher = hasher;
        }

        // ==========================================
        // PERMISOS
        // ==========================================

        // La administración de cuentas requiere que usuario y rol sigan activos en la base de datos.
        private bool EsAdmin()
        {
            int? id = HttpContext.Session.GetInt32("IdUsuario");
            return id.HasValue && _context.Usuarios.AsNoTracking()
                .Any(u => u.IdUsuario == id.Value && u.Estado && !u.ContraTemp &&
                    u.IdRolNavigation.Estado && u.IdRolNavigation.Nombre == "Administrador");
        }

        private IActionResult SinPermiso()
        {
            return StatusCode(403, new
            {
                ok = false,
                mensaje = "No tienes permisos o tu sesion ha expirado"
            });
        }

        private IActionResult Error(string mensaje)
        {
            return BadRequest(new
            {
                ok = false,
                mensaje
            });
        }

        // La tabla recibe solo los campos que necesita para mostrar y editar una cuenta.
        private object DatosUsuario(Usuario usuario, string rolNombre)
        {
            return new
            {
                idUsuario = usuario.IdUsuario,
                nombre = usuario.Nombre,
                username = usuario.Username,
                correoElectronico = usuario.CorreoElectronico,
                idRol = usuario.IdRol,
                rolNombre,
                estado = usuario.Estado
            };
        }

        // ==========================================
        // INDEX
        // ==========================================

        [HttpGet]
        public IActionResult Index()
        {
            if (!EsAdmin())
                return StatusCode(403);

            // El selector ofrece roles activos, aunque el listado incluya usuarios que ya tenían otro rol.
            ViewBag.Roles = _context.Roles
                .Where(r => r.Estado)
                .OrderBy(r => r.Nombre)
                .ToList();

            var usuarios = _context.Usuarios
                .Include(u => u.IdRolNavigation)
                .OrderByDescending(u => u.IdUsuario)
                .ToList();

            return View(usuarios);
        }

        // ==========================================
        // CREAR - GET
        // ==========================================

        [HttpGet]
        public IActionResult Crear()
        {
            if (!EsAdmin())
                return StatusCode(403);

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // CREAR - POST AJAX
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Crear(
            string nombre,
            string username,
            string correoElectronico,
            string password,
            string confirmarContraseña,
            int idRol)
        {
            if (!EsAdmin())
                return SinPermiso();

            nombre = nombre?.Trim() ?? "";
            username = username?.Trim() ?? "";
            correoElectronico = correoElectronico?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(correoElectronico) ||
                string.IsNullOrWhiteSpace(password))
            {
                return Error("Debes completar todos los campos");
            }

            if (password.Length < 8)
                return Error("La contraseña debe tener al menos 8 caracteres");

            if (password != confirmarContraseña)
                return Error("Las contraseñas no coinciden");

            if (_context.Usuarios.Any(u => u.Username == username))
                return Error("El nombre de usuario ya existe");

            if (_context.Usuarios.Any(u =>
                u.CorreoElectronico == correoElectronico))
            {
                return Error("El correo electronico ya existe");
            }

            // Se valida el rol al guardar por si se desactivó después de abrir el formulario.
            var rol = _context.Roles
                .FirstOrDefault(r => r.IdRol == idRol && r.Estado);

            if (rol == null)
                return Error("Selecciona un rol valido");

            var usuario = new Usuario
            {
                Nombre = nombre,
                Username = username,
                CorreoElectronico = correoElectronico,

                // Se inicializa el campo y se calcula el hash con la instancia de usuario antes de guardarla.
                PasswordHash = "",

                IdRol = idRol,
                ContraTemp = false,
                Estado = true
            };

            usuario.PasswordHash = _hasher.HashPassword(usuario, password);
            _context.Usuarios.Add(usuario);
            _context.SaveChanges();

            return Json(new
            {
                ok = true,
                mensaje = "Usuario creado correctamente",
                usuario = DatosUsuario(usuario, rol.Nombre)
            });
        }

        // ==========================================
        // EDITAR - GET
        // ==========================================

        [HttpGet]
        public IActionResult Editar(int id)
        {
            if (!EsAdmin())
                return StatusCode(403);

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // EDITAR - POST AJAX
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Editar(
            int idUsuario,
            string nombre,
            string username,
            string correoElectronico,
            int idRol,
            bool estado,
            string? password,
            string? confirmarContraseña)
        {
            if (!EsAdmin())
                return SinPermiso();

            var usuario = _context.Usuarios
                .FirstOrDefault(u => u.IdUsuario == idUsuario);

            if (usuario == null)
                return NotFound(new
                {
                    ok = false,
                    mensaje = "Usuario no encontrado"
                });

            nombre = nombre?.Trim() ?? "";
            username = username?.Trim() ?? "";
            correoElectronico = correoElectronico?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(correoElectronico))
            {
                return Error("Debes completar todos los campos");
            }

            // La cuenta actual queda fuera de la búsqueda para permitir conservar el mismo usuario y correo.
            if (_context.Usuarios.Any(u =>
                u.Username == username &&
                u.IdUsuario != idUsuario))
            {
                return Error("El nombre de usuario ya existe");
            }

            if (_context.Usuarios.Any(u =>
                u.CorreoElectronico == correoElectronico &&
                u.IdUsuario != idUsuario))
            {
                return Error("El correo electronico ya existe");
            }

            var rol = _context.Roles
                .FirstOrDefault(r => r.IdRol == idRol && r.Estado);

            if (rol == null)
                return Error("Selecciona un rol valido");

            // Dejar la contraseña vacía conserva la credencial existente.
            if (!string.IsNullOrWhiteSpace(password))
            {
                if (password.Length < 8)
                    return Error(
                        "La contraseña debe tener al menos 8 caracteres"
                    );

                if (password != confirmarContraseña)
                    return Error("Las contraseñas no coinciden");

                usuario.PasswordHash = _hasher.HashPassword(usuario, password);
            }

            usuario.Nombre = nombre;
            usuario.Username = username;
            usuario.CorreoElectronico = correoElectronico;
            usuario.IdRol = idRol;
            usuario.Estado = estado;

            _context.SaveChanges();

            return Json(new
            {
                ok = true,
                mensaje = "Usuario actualizado correctamente",
                usuario = DatosUsuario(usuario, rol.Nombre)
            });
        }

        // ==========================================
        // CAMBIAR ROL - GET
        // ==========================================

        [HttpGet]
        public IActionResult CambiarRol(int id)
        {
            if (!EsAdmin())
                return StatusCode(403);

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // CAMBIAR ROL - POST AJAX
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult CambiarRol(
            int idUsuario,
            int idRol,
            bool estado)
        {
            if (!EsAdmin())
                return SinPermiso();

            var usuario = _context.Usuarios
                .FirstOrDefault(u => u.IdUsuario == idUsuario);

            if (usuario == null)
                return NotFound(new
                {
                    ok = false,
                    mensaje = "Usuario no encontrado"
                });

            var rol = _context.Roles
                .FirstOrDefault(r => r.IdRol == idRol && r.Estado);

            if (rol == null)
                return Error("El rol seleccionado no es valido");

            // Esta acción rápida solo cambia el rol y el estado de la cuenta seleccionada.
            usuario.IdRol = idRol;
            usuario.Estado = estado;

            _context.SaveChanges();

            return Json(new
            {
                ok = true,
                mensaje = "Rol y estado actualizados correctamente",
                usuario = DatosUsuario(usuario, rol.Nombre)
            });
        }

        // ==========================================
        // ELIMINAR - POST AJAX
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Eliminar(int id)
        {
            if (!EsAdmin())
                return SinPermiso();

            var usuario = _context.Usuarios
                .FirstOrDefault(u => u.IdUsuario == id);

            if (usuario == null)
                return NotFound(new
                {
                    ok = false,
                    mensaje = "Usuario no encontrado"
                });

            // El administrador debe conservar su propia cuenta mientras gestiona las demás.
            int? idActual = HttpContext.Session.GetInt32("IdUsuario");

            if (idActual == usuario.IdUsuario)
                return Error("No puedes eliminar tu propia cuenta");

            try
            {
                _context.Usuarios.Remove(usuario);
                _context.SaveChanges();

                return Json(new
                {
                    ok = true,
                    mensaje = "Usuario eliminado correctamente"
                });
            }
            catch (DbUpdateException)
            {
                return Error(
                    "No se puede eliminar porque el usuario tiene registros relacionados"
                );
            }
        }

        // ==========================================
        // PERFIL - GET
        // ==========================================

        [HttpGet]
        public IActionResult Perfil()
        {
            // La sesión determina el perfil que se va a mostrar, incluso si se abre la ruta directamente.
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario == null)
                return RedirectToAction("Index", "Seguridad");

            var usuario = _context.Usuarios
                .Include(u => u.IdRolNavigation)
                .FirstOrDefault(u => u.IdUsuario == idUsuario.Value);

            if (usuario == null)
                return RedirectToAction("Index", "Seguridad");

            return View(usuario);
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> FotoPerfil(CancellationToken cancellationToken)
        {
            var idUsuario = await ObtenerIdParaFotoAsync(cancellationToken);
            if (idUsuario is not int id)
                return Unauthorized(new { mensaje = "Inicia sesión para consultar tu foto." });

            var imagen = await _context.UsuariosFotos
                .Where(f => f.IdUsuario == id)
                .Select(f => f.Imagen)
                .SingleOrDefaultAsync(cancellationToken);

            // La ausencia de foto es un resultado válido y permite mostrar las iniciales.
            if (imagen == null)
                return NoContent();

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            return File(imagen, "image/jpeg");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(MaximoBytesFoto + 16 * 1024)]
        public async Task<IActionResult> GuardarFotoPerfil(IFormFile? foto, CancellationToken cancellationToken)
        {
            var idUsuario = await ObtenerIdParaFotoAsync(cancellationToken);
            if (idUsuario is not int id)
                return Unauthorized(new { mensaje = "Inicia sesión para guardar tu foto." });

            // El navegador envía un JPEG ya recortado. Se comprueban el tamaño y las dimensiones antes de guardarlo.
            if (foto == null || foto.Length == 0 || foto.Length > MaximoBytesFoto ||
                !string.Equals(foto.ContentType, "image/jpeg", StringComparison.OrdinalIgnoreCase))
            {
                return Error("Envía una imagen JPEG de hasta 2 MB.");
            }

            using var datos = new MemoryStream((int)foto.Length);
            await foto.CopyToAsync(datos, cancellationToken);
            var imagen = datos.ToArray();
            if (!EsJpegDePerfil(imagen))
                return Error("La foto debe ser una imagen JPEG de 320 × 320 píxeles.");

            // La clave primaria permite insertar o reemplazar la foto en una sola operación.
            await _context.Database.ExecuteSqlInterpolatedAsync($@"
                INSERT INTO usuarios_fotos (id_usuario, imagen)
                VALUES ({id}, {imagen})
                ON DUPLICATE KEY UPDATE imagen = VALUES(imagen)", cancellationToken);

            return NoContent();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EliminarFotoPerfil(CancellationToken cancellationToken)
        {
            var idUsuario = await ObtenerIdParaFotoAsync(cancellationToken);
            if (idUsuario is not int id)
                return Unauthorized(new { mensaje = "Inicia sesión para eliminar tu foto." });

            // El borrado por ID también permite confirmar la operación si la imagen ya había sido retirada.
            await _context.UsuariosFotos
                .Where(f => f.IdUsuario == id)
                .ExecuteDeleteAsync(cancellationToken);

            return NoContent();
        }

        // Las tres operaciones de foto obtienen el ID de la sesión y comprueban que la cuenta siga activa.
        private async Task<int?> ObtenerIdParaFotoAsync(CancellationToken cancellationToken)
        {
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");
            if (idUsuario is not int id)
                return null;

            var activo = await _context.Usuarios.AnyAsync(
                u => u.IdUsuario == id && u.Estado && !u.ContraTemp && u.IdRolNavigation.Estado,
                cancellationToken);
            return activo ? id : null;
        }

        private static bool EsJpegDePerfil(ReadOnlySpan<byte> imagen)
        {
            // Se comprueban los marcadores de inicio y fin antes de recorrer los segmentos JPEG.
            if (imagen.Length < 4 || imagen[0] != 0xff || imagen[1] != 0xd8 ||
                imagen[^2] != 0xff || imagen[^1] != 0xd9)
                return false;

            // Los encabezados SOF0 y SOF2 de JPEG contienen las dimensiones.
            int posicion = 2;
            while (posicion + 3 < imagen.Length && imagen[posicion++] == 0xff)
            {
                while (posicion < imagen.Length && imagen[posicion] == 0xff)
                    posicion++;

                if (posicion + 2 >= imagen.Length)
                    return false;

                byte marcador = imagen[posicion++];
                int longitud = (imagen[posicion] << 8) | imagen[posicion + 1];
                // Cada segmento debe caber en el archivo. La búsqueda de dimensiones acaba al llegar a los datos comprimidos.
                if (longitud < 2 || longitud > imagen.Length - posicion || marcador == 0xda)
                    return false;

                if (marcador is 0xc0 or 0xc2)
                {
                    if (longitud < 11 || imagen[posicion + 2] != 8)
                        return false;

                    int alto = (imagen[posicion + 3] << 8) | imagen[posicion + 4];
                    int ancho = (imagen[posicion + 5] << 8) | imagen[posicion + 6];
                    return alto == LadoFoto && ancho == LadoFoto;
                }

                posicion += longitud;
            }

            return false;
        }

        // ==========================================
        // PERFIL - POST
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Perfil(
            string nombre,
            string username,
            string correoElectronico,
            string? password,
            string? confirmarContraseña)
        {
            // La edición personal usa el ID de sesión y mantiene el rol y el estado asignados por el administrador.
            int? idUsuario = HttpContext.Session.GetInt32("IdUsuario");

            if (idUsuario == null)
                return RedirectToAction("Index", "Seguridad");

            var usuario = _context.Usuarios
                .Include(u => u.IdRolNavigation)
                .FirstOrDefault(u => u.IdUsuario == idUsuario.Value);

            if (usuario == null)
                return RedirectToAction("Index", "Seguridad");

            nombre = nombre?.Trim() ?? "";
            username = username?.Trim() ?? "";
            correoElectronico = correoElectronico?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(username) ||
                string.IsNullOrWhiteSpace(correoElectronico))
            {
                ViewBag.Error = "Debes completar todos los campos";
                return View(usuario);
            }

            if (_context.Usuarios.Any(u =>
                u.Username == username &&
                u.IdUsuario != usuario.IdUsuario))
            {
                ViewBag.Error = "El nombre de usuario ya existe";
                return View(usuario);
            }

            if (_context.Usuarios.Any(u =>
                u.CorreoElectronico == correoElectronico &&
                u.IdUsuario != usuario.IdUsuario))
            {
                ViewBag.Error = "El correo electronico ya existe";
                return View(usuario);
            }

            if (!string.IsNullOrWhiteSpace(password))
            {
                if (password.Length < 8)
                {
                    ViewBag.Error =
                        "La contraseña debe tener al menos 8 caracteres";
                    return View(usuario);
                }

                if (password != confirmarContraseña)
                {
                    ViewBag.Error = "Las contraseñas no coinciden";
                    return View(usuario);
                }

                // La nueva contraseña sustituye al hash anterior solo después de validar su confirmación.
                usuario.PasswordHash = _hasher.HashPassword(usuario, password);
            }

            usuario.Nombre = nombre;
            usuario.Username = username;
            usuario.CorreoElectronico = correoElectronico;

            _context.SaveChanges();

            ViewBag.Exito = "Perfil actualizado correctamente";

            return View(usuario);
        }
    }
}
