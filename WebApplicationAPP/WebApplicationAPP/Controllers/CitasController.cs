using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using WebApplicationAPP.Models;
using WebApplicationAPP.Helpers;
using WebApplicationAPP.Services;

namespace WebApplicationAPP.Controllers
{
    // La misma vista sirve a los tres roles. El servidor restringe las consultas y las operaciones
    // según los permisos y la relación del usuario con cada cita.
    public class CitasController : Controller
    {
        private readonly YampiBarbershopContext _context;

        public CitasController(YampiBarbershopContext context) => _context = context;

        private Usuario? UsuarioActual()
        {
            int? id = HttpContext.Session.GetInt32("IdUsuario");
            if (!id.HasValue) return null;
            return _context.Usuarios.AsNoTracking()
                .Include(u => u.IdRolNavigation)
                .FirstOrDefault(u => u.IdUsuario == id.Value && u.Estado && !u.ContraTemp && u.IdRolNavigation.Estado);
        }

        private HashSet<string>? _permisosActuales;

        private bool Permiso(Usuario usuario, string clave)
        {
            if (EsAdmin(usuario)) return true;
            // El controlador reutiliza los permisos durante esta solicitud para evitar una consulta por botón.
            _permisosActuales ??= PermisosHelper.ObtenerPermisos(_context, usuario);
            return _permisosActuales.Contains(clave);
        }

        private static bool EsAdmin(Usuario usuario) =>
            usuario.IdRolNavigation.Nombre == "Administrador";

        private static bool EsCliente(Usuario usuario) =>
            usuario.IdRolNavigation.Nombre == "Cliente";

        private static bool EsBarbero(Usuario usuario) =>
            usuario.IdRolNavigation.Nombre == "Barbero";

        private IActionResult SinAcceso(Usuario? usuario) =>
            usuario == null ? RedirectToAction("Index", "Seguridad") : StatusCode(403);

        // La relación con la cuenta permite distinguir clientes con nombres idénticos.
        private int? ClienteActualId(Usuario usuario) => _context.Clientes
            .Where(c => c.IdUsuario == usuario.IdUsuario)
            .Select(c => (int?)c.IdCliente)
            .FirstOrDefault();

        // El acceso al portal y las acciones disponibles se evalúan por separado para admitir permisos parciales.
        private bool PuedeVerPortal(Usuario u) => EsAdmin(u) ||
            ((EsCliente(u) || EsBarbero(u)) &&
             (Permiso(u, "Citas/MisCitas") ||
              Permiso(u, "Citas/Crear") ||
              Permiso(u, "Citas/HorariosDisponibles")));

        private bool PuedeCrear(Usuario u) => EsAdmin(u) ||
            ((EsCliente(u) || EsBarbero(u)) && Permiso(u, "Citas/Crear"));

        private bool PuedeHorarios(Usuario u) => EsAdmin(u) ||
            ((EsCliente(u) || EsBarbero(u)) &&
             (Permiso(u, "Citas/HorariosDisponibles") || Permiso(u, "Citas/Crear")));

        private bool PuedeMisCitas(Usuario u) => EsAdmin(u) ||
            ((EsCliente(u) || EsBarbero(u)) && Permiso(u, "Citas/MisCitas"));

        private bool PuedeEditar(Usuario u) => EsAdmin(u) ||
            ((EsCliente(u) || EsBarbero(u)) && Permiso(u, "Citas/Editar"));

        private bool PuedeCancelar(Usuario u) => EsAdmin(u) ||
            ((EsCliente(u) || EsBarbero(u)) && Permiso(u, "Citas/Cancelar"));

        // El cliente puede tener una sola cita activa por turno, incluso entre barberos distintos.
        private bool ClienteYaReservo(int idCliente, DateOnly fecha, TimeOnly hora, int? excluirCita = null) =>
            _context.Citas.Any(c => c.IdCliente == idCliente &&
                c.Fecha == fecha && c.Hora == hora && c.Estado == "Activa" &&
                (!excluirCita.HasValue || c.IdCita != excluirCita.Value));

        // La consulta base restringe tanto el listado como la cita que se puede abrir para editar.
        [HttpGet]
        public IActionResult Index(int? editarId, DateOnly? fechaHorarios)
        {
            var usuario = UsuarioActual();
            if (usuario == null || !PuedeVerPortal(usuario)) return SinAcceso(usuario);

            bool admin = EsAdmin(usuario);
            bool barbero = EsBarbero(usuario);
            int? clienteId = EsCliente(usuario) ? ClienteActualId(usuario) : null;
            var consulta = _context.Citas.AsNoTracking()
                .Include(c => c.IdClienteNavigation).AsQueryable();

            if (barbero)
            {
                // El barbero nunca puede leer la agenda de otro barbero.
                consulta = consulta.Where(c => c.IdBarbero == usuario.IdUsuario);
            }
            else if (!admin)
            {
                // Un cliente solo consulta sus propias citas vinculadas por ID.
                consulta = clienteId.HasValue
                    ? consulta.Where(c => c.IdCliente == clienteId.Value)
                    : consulta.Where(c => false);
            }

            var citas = PuedeMisCitas(usuario)
                ? consulta.OrderBy(c => c.Fecha).ThenBy(c => c.Hora).ToList()
                : new List<Cita>();


            // El conjunto de citas visibles acota la consulta de llegadas a los registros que se van a mostrar.
            var idsCitas = citas.Select(c => c.IdCita).ToList();

            // La vista usa estos ID para ocultar acciones de reservas que ya pasaron a atención.

            var citasRecibidas = _context.Atencions
                .AsNoTracking()
                .Where(a => a.IdCita.HasValue &&
                            idsCitas.Contains(a.IdCita.GetValueOrDefault()))
                .Select(a => a.IdCita.GetValueOrDefault())
                .ToHashSet();


            ViewBag.CitasRecibidas = citasRecibidas;


            ViewBag.EsAdministrador = admin;
            ViewBag.EsBarbero = barbero;
            ViewBag.EsCliente = EsCliente(usuario);
            ViewBag.PuedeCrear = PuedeCrear(usuario);
            ViewBag.PuedeHorarios = PuedeHorarios(usuario);
            ViewBag.PuedeMisCitas = PuedeMisCitas(usuario);
            ViewBag.PuedeEditar = PuedeEditar(usuario);
            ViewBag.PuedeCancelar = PuedeCancelar(usuario);
            ViewBag.PuedeRecibir = EsAdmin(usuario) ||
                (EsBarbero(usuario) && Permiso(usuario, "Atencion/RegistrarDesdeCita"));
            ViewBag.SinVinculacion = EsCliente(usuario) && !clienteId.HasValue;

            // Solo el administrador y los clientes pueden escoger cualquier barbero.
            // El barbero autorizado para crear reservas solo se puede elegir a si mismo.
            var barberosConsulta = _context.Usuarios.AsNoTracking()
                .Where(u => u.IdRolNavigation.Nombre == "Barbero" &&
                    u.IdRolNavigation.Estado && u.Estado && !u.ContraTemp);
            if (barbero)
                barberosConsulta = barberosConsulta.Where(u => u.IdUsuario == usuario.IdUsuario);
            ViewBag.Barberos = barberosConsulta.OrderBy(u => u.Nombre).ToList();

            // Abrir la edición mediante un enlace directo exige las mismas comprobaciones de propiedad que el listado.
            if (editarId.HasValue && PuedeEditar(usuario))
            {
                var citaEditar = consulta.FirstOrDefault(c => c.IdCita == editarId.Value);

                if (citaEditar != null &&
                    citaEditar.Estado == "Activa" &&
                    !citasRecibidas.Contains(citaEditar.IdCita))
                {
                    ViewBag.CitaEditar = citaEditar;
                }

            }

            if (fechaHorarios.HasValue && PuedeHorarios(usuario))
            {
                ViewBag.FechaHorarios = fechaHorarios.Value;
                ViewBag.Disponibilidades = ObtenerDisponibilidad(
                    fechaHorarios.Value, barbero ? usuario.IdUsuario : null,
                    EsCliente(usuario) ? clienteId : null);
            }
            return View(citas);
        }

        // Compatibilidad de enlaces antiguos, sin una segunda vista.
        [HttpGet]
        public IActionResult MisCitas() => RedirectToAction(nameof(Index));

        [HttpGet]
        public IActionResult Crear()
        {
            var u = UsuarioActual();
            return u != null && PuedeCrear(u) ? RedirectToAction(nameof(Index)) : SinAcceso(u);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Crear(DateOnly fecha, TimeOnly hora, int idBarbero, int? idCliente)
        {
            var u = UsuarioActual();
            if (u == null || !PuedeCrear(u)) return SinAcceso(u);

            var barbero = AgendaBarberoService.BuscarBarbero(_context, idBarbero);
            if (barbero == null || !AgendaBarberoService.EsHorarioValido(fecha, hora))
            {
                TempData["ErrorCita"] = "Selecciona un barbero y un turno futuro habil (7:00 a 20:30).";
                return RedirectToAction(nameof(Index));
            }

            // Administrador y barbero autorizado seleccionan cliente existente;
            // el cliente autenticado solo puede reservar a su propio nombre.
            bool admin = EsAdmin(u);
            bool barberoAutorizado = EsBarbero(u);
            if (barberoAutorizado && idBarbero != u.IdUsuario)
                return StatusCode(403);

            if ((admin || barberoAutorizado) &&
                (!idCliente.HasValue || !_context.Clientes.Any(c => c.IdCliente == idCliente.Value)))
            {
                TempData["ErrorCita"] = "Selecciona el cliente para la reserva administrativa.";
                return RedirectToAction(nameof(Index));
            }
            try
            {
                // Se comprueba el turno dentro de la transacción para resolver solicitudes simultáneas sobre la misma hora.
                using var tx = _context.Database.BeginTransaction(IsolationLevel.Serializable);
                if (AgendaBarberoService.Ocupado(_context, barbero.IdUsuario, barbero.Nombre, fecha, hora))
                {
                    TempData["ErrorCita"] = "Ese turno ya esta ocupado.";
                    return RedirectToAction(nameof(Index));
                }
                Cliente? cliente = null;
                // Una cuenta antigua puede reservar por primera vez sin tener todavía una ficha de cliente vinculada.
                if (EsCliente(u))
                {
                    cliente = _context.Clientes.FirstOrDefault(c => c.IdUsuario == u.IdUsuario);
                    if (cliente == null)
                    {
                        cliente = new Cliente
                        {
                            IdUsuario = u.IdUsuario,
                            Nombre = u.Nombre,
                            Email = u.CorreoElectronico,
                            Telefono = "00000000",
                            FechaRegistro = AgendaBarberoService.AhoraCostaRica()
                        };
                        _context.Clientes.Add(cliente);
                        _context.SaveChanges();
                    }
                }
                int idClienteReserva = (admin || barberoAutorizado)
                    ? idCliente!.Value : cliente!.IdCliente;
                // No permitir dos citas activas del MISMO cliente en un turno,
                // aunque correspondan a distintos barberos.
                if (ClienteYaReservo(idClienteReserva, fecha, hora))
                {
                    TempData["ErrorCita"] =
                        "Este cliente ya tiene una cita activa a esa hora con otro barbero.";
                    return RedirectToAction(nameof(Index));
                }
                _context.Citas.Add(new Cita
                {
                    IdCliente = idClienteReserva,
                    IdBarbero = barbero.IdUsuario,
                    Fecha = fecha,
                    Hora = hora,
                    Barbero = barbero.Nombre,
                    Estado = "Activa"
                });
                _context.SaveChanges();
                tx.Commit();
                TempData["MensajeCita"] = "Cita creada; ahora aparece en la agenda del barbero.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorCita"] = "El turno se reservo simultaneamente o los datos ya cambiaron.";
            }
            catch (System.Data.Common.DbException)
            {
                // Si dos solicitudes compiten por el mismo turno, la base puede cancelar una de las transacciones.
                TempData["ErrorCita"] = "Otra reserva se registro al mismo tiempo. Consulta de nuevo los horarios.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult Editar(Cita cita)
        {
            var u = UsuarioActual();
            if (u == null || !PuedeEditar(u)) return SinAcceso(u);
            bool admin = EsAdmin(u);
            bool barberoActual = EsBarbero(u);
            int? clienteId = (!admin && !barberoActual) ? ClienteActualId(u) : null;
            using var tx = _context.Database.BeginTransaction(IsolationLevel.Serializable);
            // La autorización se decide con la cita guardada antes de aceptar los cambios de horario.
            var original = _context.Citas.FirstOrDefault(c => c.IdCita == cita.IdCita);
            if (original == null) return NotFound();
            if (!admin && (barberoActual
                ? original.IdBarbero != u.IdUsuario
                : !clienteId.HasValue || original.IdCliente != clienteId.Value)) return StatusCode(403);
            // Un barbero no puede transferir su cita a otro barbero.
            if (barberoActual && cita.IdBarbero != u.IdUsuario) return StatusCode(403);

            if (original.Estado != "Activa")
            {
                TempData["ErrorCita"] =
                    "Solo se pueden editar citas activas.";

                return RedirectToAction(nameof(Index));
            }

            // Una vez registrada la llegada, el servicio se gestiona desde Atención.
            if (_context.Atencions.Any(a => a.IdCita == original.IdCita))
            {
                TempData["ErrorCita"] =
                    "No puedes editar esta cita porque el barbero ya recibio al cliente.";

                return RedirectToAction(nameof(Index));
            }


            var barbero = AgendaBarberoService.BuscarBarbero(_context, cita.IdBarbero ?? 0);
            if (barbero == null || !AgendaBarberoService.EsHorarioValido(cita.Fecha, cita.Hora))
            {
                TempData["ErrorCita"] = "La fecha, hora o barbero no es valido.";
                return RedirectToAction(nameof(Index), new { editarId = cita.IdCita });
            }
            try
            {
                // Al conservar el turno, la propia reserva debe excluirse de ambas comprobaciones de disponibilidad.
                if (AgendaBarberoService.Ocupado(_context, barbero.IdUsuario, barbero.Nombre,
                    cita.Fecha, cita.Hora, original.IdCita))
                {
                    TempData["ErrorCita"] = "El horario seleccionado esta ocupado.";
                    return RedirectToAction(nameof(Index), new { editarId = cita.IdCita });
                }
                if (ClienteYaReservo(original.IdCliente, cita.Fecha, cita.Hora, original.IdCita))
                {
                    TempData["ErrorCita"] =
                        "Este cliente ya tiene otra cita activa en ese turno.";
                    return RedirectToAction(nameof(Index), new { editarId = cita.IdCita });
                }
                // Se actualizan únicamente el barbero y el horario. La cita conserva su cliente y su estado.
                original.Fecha = cita.Fecha;
                original.Hora = cita.Hora;
                original.Barbero = barbero.Nombre;
                original.IdBarbero = barbero.IdUsuario;
                _context.SaveChanges();
                tx.Commit();
                TempData["MensajeCita"] = "Cita actualizada correctamente.";
            }
            catch (DbUpdateException)
            {
                TempData["ErrorCita"] = "El turno ya no esta disponible.";
            }
            catch (System.Data.Common.DbException)
            {
                TempData["ErrorCita"] = "Los horarios cambiaron mientras se editaba la cita. Intenta nuevamente.";
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Cancelar(int id)
        {
            var u = UsuarioActual();
            if (u == null || !PuedeCancelar(u)) return SinAcceso(u);
            using var tx = _context.Database.BeginTransaction(IsolationLevel.Serializable);
            var cita = _context.Citas.FirstOrDefault(c => c.IdCita == id);
            if (cita == null) return NotFound();
            if (!EsAdmin(u) && (EsBarbero(u)
                ? cita.IdBarbero != u.IdUsuario
                : cita.IdCliente != ClienteActualId(u))) return StatusCode(403);

            if (cita.Estado != "Activa")
            {
                TempData["ErrorCita"] =
                    "Solo se pueden cancelar citas activas.";

                return RedirectToAction(nameof(Index));
            }

            // Una llegada registrada debe retirarse desde Atención para actualizar ambos estados a la vez.
            if (_context.Atencions.Any(a => a.IdCita == id))
            {
                TempData["ErrorCita"] =
                    "No puedes cancelar esta cita porque el cliente ya fue recibido.";

                return RedirectToAction(nameof(Index));
            }

            cita.Estado = "Cancelada";
            _context.SaveChanges();
            tx.Commit();
            TempData["MensajeCita"] = "Cita cancelada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Bloquear(int id)
        {
            var u = UsuarioActual();
            if (u == null || !EsAdmin(u)) return SinAcceso(u);
            using var tx = _context.Database.BeginTransaction(IsolationLevel.Serializable);
            var cita = _context.Citas.FirstOrDefault(c => c.IdCita == id);
            if (cita == null) return NotFound();

            if (cita.Estado != "Activa")
            {
                TempData["ErrorCita"] =
                    "Solo se pueden bloquear citas activas.";

                return RedirectToAction(nameof(Index));
            }

            if (_context.Atencions.Any(a => a.IdCita == id))
            {
                TempData["ErrorCita"] =
                    "No puedes bloquear esta cita porque ya ingreso al modulo de Atencion.";

                return RedirectToAction(nameof(Index));
            }

            // El bloqueo administrativo conserva el turno ocupado en las consultas de disponibilidad.
            cita.Estado = "Bloqueada";
            _context.SaveChanges();
            tx.Commit();
            TempData["MensajeCita"] = "Cita bloqueada correctamente.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult HorariosDisponibles(DateOnly fecha)
        {
            var u = UsuarioActual();
            if (u == null || !PuedeHorarios(u)) return SinAcceso(u);
            if (fecha == default)
            {
                TempData["ErrorCita"] = "Debes seleccionar una fecha.";
                return RedirectToAction(nameof(Index));
            }
            if (fecha.DayOfWeek == DayOfWeek.Sunday)
            {
                TempData["ErrorCita"] = "Los domingos la barberia esta cerrada. Selecciona otro dia.";
                return RedirectToAction(nameof(Index));
            }
            // La fecha viaja en la URL para que actualizar la página repita la consulta de horarios.
            return RedirectToAction(nameof(Index), new { fechaHorarios = fecha });
        }

        // Horarios por id de barbero; nunca por nombre como identidad.
        [HttpGet]
        public IActionResult HorariosOcupados(int idBarbero, DateOnly fecha, int? excluirId = null, int? idCliente = null)
        {
            var u = UsuarioActual();
            if (u == null || (!PuedeCrear(u) && !PuedeEditar(u))) return SinAcceso(u);
            if (EsBarbero(u) && idBarbero != u.IdUsuario)
                return StatusCode(403);
            var barber = AgendaBarberoService.BuscarBarbero(_context, idBarbero);
            if (barber == null || fecha == default)
                return BadRequest(new { error = "Selecciona barbero y fecha." });

            // Solo se puede omitir una cita de la consulta si el solicitante está autorizado para editarla.
            if (excluirId.HasValue)
            {
                bool permitido = PuedeEditar(u) && _context.Citas.Any(c =>
                    c.IdCita == excluirId && c.Estado == "Activa" &&
                    (EsAdmin(u) || (EsBarbero(u)
                        ? c.IdBarbero == u.IdUsuario
                        : c.IdCliente == ClienteActualId(u))));
                if (!permitido) excluirId = null;
            }
            // El cliente siempre se deduce de la sesion. Los administrativos
            // pueden consultar los turnos de un cliente que hayan seleccionado.
            if (EsCliente(u) && idCliente.HasValue) return StatusCode(403);
            int? clienteConsulta = EsCliente(u) ? ClienteActualId(u) : idCliente;
            // En Editar el cliente no se cambia: obtenerlo del registro real
            // cuando el administrador/barbero no lo envia en la consulta.
            if (!EsCliente(u) && !clienteConsulta.HasValue && excluirId.HasValue)
                clienteConsulta = _context.Citas.AsNoTracking()
                    .Where(c => c.IdCita == excluirId.Value)
                    .Select(c => (int?)c.IdCliente).FirstOrDefault();
            if (clienteConsulta.HasValue && !EsCliente(u) &&
                !_context.Clientes.Any(c => c.IdCliente == clienteConsulta.Value))
                return BadRequest(new { error = "Cliente no encontrado." });

            var horasBarbero = _context.Citas.AsNoTracking()
                .Where(c => c.Fecha == fecha &&
                    (c.Estado == "Activa" || c.Estado == "Bloqueada") &&
                    (c.IdBarbero == barber.IdUsuario ||
                        (c.IdBarbero == null && c.Barbero == barber.Nombre)) &&
                    (!excluirId.HasValue || c.IdCita != excluirId.Value))
                .Select(c => c.Hora).ToList();

            var horasCliente = clienteConsulta.HasValue
                ? _context.Citas.AsNoTracking()
                    .Where(c => c.IdCliente == clienteConsulta.Value && c.Fecha == fecha &&
                        c.Estado == "Activa" &&
                        (!excluirId.HasValue || c.IdCita != excluirId.Value))
                    .Select(c => c.Hora).ToList()
                : new List<TimeOnly>();
            // El selector recibe la unión de los conflictos del cliente y del barbero sin revelar datos de otras citas.
            var ocupadas = horasBarbero.Concat(horasCliente).Distinct()
                .OrderBy(h => h).Select(h => h.ToString("HH:mm")).ToList();
            return Json(new
            {
                horasOcupadas = ocupadas,
                horasOcupadasCliente = horasCliente.Distinct()
                    .Select(h => h.ToString("HH:mm")).ToList()
            });
        }

        private List<DisponibilidadDiaVM> ObtenerDisponibilidad(
            DateOnly fecha, int? soloBarberoId = null, int? clienteConsulta = null)
        {
            var barberosQuery = _context.Usuarios.AsNoTracking()
                .Where(b => b.Estado && !b.ContraTemp && b.IdRolNavigation.Estado &&
                    b.IdRolNavigation.Nombre == "Barbero");
            if (soloBarberoId.HasValue)
                barberosQuery = barberosQuery.Where(b => b.IdUsuario == soloBarberoId.Value);
            var barberos = barberosQuery
                .Select(b => new { b.IdUsuario, b.Nombre }).OrderBy(b => b.Nombre).ToList();
            // Se cargan los turnos ocupados del día una sola vez para calcular las horas libres de cada barbero.
            var ocupadas = _context.Citas.AsNoTracking()
                .Where(c => c.Fecha == fecha && (c.Estado == "Activa" || c.Estado == "Bloqueada"))
                .Select(c => new { c.IdBarbero, c.Barbero, c.Hora }).ToList();
            // En la cuenta Cliente el horario propio queda bloqueado
            // visualmente para TODOS los barberos, no solo para el original.
            var ocupadasCliente = clienteConsulta.HasValue
                ? _context.Citas.AsNoTracking()
                    .Where(c => c.Fecha == fecha && c.IdCliente == clienteConsulta.Value &&
                        c.Estado == "Activa")
                    .Select(c => c.Hora).ToList().ToHashSet()
                : new HashSet<TimeOnly>();

            return barberos.Select(b => new DisponibilidadDiaVM
            {
                IdBarbero = b.IdUsuario,
                Barbero = b.Nombre,
                HorasDisponibles = Enumerable.Range(0, 28)
                    .Select(i => new TimeOnly(7, 0).AddMinutes(i * 30))
                    .Where(h => AgendaBarberoService.EsHorarioValido(fecha, h) &&
                        !ocupadasCliente.Contains(h) &&
                        !ocupadas.Any(c => c.Hora == h &&
                            (c.IdBarbero == b.IdUsuario ||
                             (c.IdBarbero == null && c.Barbero == b.Nombre))))
                    .Select(h => h.ToString("HH:mm")).ToList()
            }).ToList();
        }

        // La búsqueda devuelve como máximo diez coincidencias y limita los datos de cada cliente.
        // Solo pueden buscar clientes quienes gestionan reservas para terceros.
        [HttpGet]
        public IActionResult BuscarClientes(string? q)
        {
            var usuario = UsuarioActual();
            if (usuario == null || !PuedeCrear(usuario) || EsCliente(usuario))
                return SinAcceso(usuario);

            q = (q ?? string.Empty).Trim();
            if (q.Length < 2) return Json(Array.Empty<object>());
            if (q.Length > 100) return BadRequest(new { mensaje = "Busqueda demasiado larga." });

            var consulta = _context.Clientes.AsNoTracking().AsQueryable();
            // Un término numérico también puede identificar al cliente por su ID.
            if (int.TryParse(q, out int numero))
            {
                consulta = consulta.Where(c =>
                    c.IdCliente == numero || c.Nombre.Contains(q) || c.Telefono.Contains(q));
            }
            else
            {
                consulta = consulta.Where(c => c.Nombre.Contains(q) || c.Telefono.Contains(q));
            }

            var clientes = consulta
                .OrderBy(c => c.Nombre)
                .ThenBy(c => c.IdCliente)
                .Take(10)
                .Select(c => new
                {
                    id = c.IdCliente,
                    nombre = c.Nombre,
                    telefono = c.Telefono
                }).ToList();

            return Json(clientes);
        }

        // El registro rápido acepta solo datos de contacto y deja la ficha sin vincular a una cuenta.
        public sealed class ClienteRapidoDto
        {
            public string? Nombre { get; set; }
            public string? Telefono { get; set; }
            public string? Email { get; set; }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public IActionResult RegistrarClienteRapido([FromBody] ClienteRapidoDto? datos)
        {
            var usuario = UsuarioActual();
            if (usuario == null || !PuedeCrear(usuario) || EsCliente(usuario))
                return SinAcceso(usuario);

            if (datos == null)
                return BadRequest(new { mensaje = "No se recibieron datos." });

            string nombre = (datos.Nombre ?? string.Empty).Trim();
            string telefono = (datos.Telefono ?? string.Empty).Trim();
            string correo = (datos.Email ?? string.Empty).Trim();

            if (nombre.Length < 3 || nombre.Length > 100)
                return BadRequest(new { mensaje = "El nombre debe tener entre 3 y 100 caracteres." });

            if (telefono.Length > 20 ||
                !System.Text.RegularExpressions.Regex.IsMatch(telefono, @"^[0-9+()\s-]+$") ||
                System.Text.RegularExpressions.Regex.Replace(telefono, @"\D", "").Length < 8)
                return BadRequest(new { mensaje = "Ingresa un telefono valido." });

            if (correo.Length > 100 ||
                (correo.Length > 0 &&
                 !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(correo)))
                return BadRequest(new { mensaje = "Ingresa un correo valido." });

            // Se comparan formatos equivalentes del teléfono antes de crear otra ficha.
            string numeroComparacion = telefono.Replace(" ", "").Replace("-", "")
                .Replace("(", "").Replace(")", "");

            bool telefonoExiste = _context.Clientes.Any(c =>
                c.Telefono.Replace(" ", "").Replace("-", "")
                    .Replace("(", "").Replace(")", "") == numeroComparacion);
            bool correoExiste = correo.Length > 0 && _context.Clientes.Any(c => c.Email == correo);

            if (telefonoExiste || correoExiste)
                return Conflict(new { mensaje = "Ya existe un cliente con ese telefono o correo. Buscalo antes de registrar otro." });

            var nuevo = new Cliente
            {
                Nombre = nombre,
                Telefono = telefono,
                Email = correo.Length == 0 ? null : correo,
                FechaRegistro = AgendaBarberoService.AhoraCostaRica()
            };

            try
            {
                _context.Clientes.Add(nuevo);
                _context.SaveChanges();
                return Json(new { id = nuevo.IdCliente, nombre = nuevo.Nombre, telefono = nuevo.Telefono });
            }
            catch (DbUpdateException)
            {
                return Conflict(new { mensaje = "No se pudo registrar el cliente. Verifica que no exista ya." });
            }
        }
    }
}
