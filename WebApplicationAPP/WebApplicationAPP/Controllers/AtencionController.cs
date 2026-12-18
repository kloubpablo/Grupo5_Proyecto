using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebApplicationAPP.Helpers;
using WebApplicationAPP.Models;
using WebApplicationAPP.Services;

namespace WebApplicationAPP.Controllers;

// La agenda muestra las reservas pendientes y la cola refleja a los clientes que ya llegaron.
public class AtencionController : Controller
{
    private readonly YampiBarbershopContext _db;
    public AtencionController(YampiBarbershopContext db) => _db = db;

    // Se vuelve a consultar la cuenta para aplicar cambios de rol o de estado durante la sesión.
    private Usuario? Actual()
    {
        int? id = HttpContext.Session.GetInt32("IdUsuario");
        if (!id.HasValue) return null;
        return _db.Usuarios.Include(u => u.IdRolNavigation).AsNoTracking()
            .FirstOrDefault(u => u.IdUsuario == id && u.Estado && !u.ContraTemp &&
                u.IdRolNavigation.Estado &&
                (u.IdRolNavigation.Nombre == "Administrador" || u.IdRolNavigation.Nombre == "Barbero"));
    }

    private bool Permiso(Usuario u, string clave) =>
        AgendaBarberoService.EsAdministrador(u) ||
        PermisosHelper.TienePermiso(_db, u, clave);

    private IActionResult SinAcceso(Usuario? u) =>
        u == null && !HttpContext.Session.GetInt32("IdUsuario").HasValue
            ? RedirectToAction("Index", "Seguridad")
            : StatusCode(403);

    [HttpGet]
    public IActionResult Index()
    {
        var u = Actual();
        if (u == null || !Permiso(u, "Atencion/Index")) return SinAcceso(u);

        bool admin = AgendaBarberoService.EsAdministrador(u);
        var ahora = AgendaBarberoService.AhoraCostaRica();
        var hoy = DateOnly.FromDateTime(ahora);

        var query = _db.Atencions.AsNoTracking()
            .Include(a => a.IdClienteNavigation)
            .Include(a => a.IdCitaNavigation).AsQueryable();
        if (!admin) query = query.Where(a => a.IdBarbero == u.IdUsuario);

        // El personal ve toda su cola activa. Solo el historial se limita a los 150 registros más recientes.
        var activos = query.Where(a => a.Estado == "En espera" || a.Estado == "En servicio")
            .OrderBy(a => a.IdAtencion).ToList();
        var historial = Permiso(u, "Atencion/Historial")
            ? query.Where(a => a.Estado == "Finalizado" || a.Estado == "Cancelado")
                .OrderByDescending(a => a.IdAtencion).Take(150).ToList()
            : new List<Atencion>();

        // Una cita recibida ya aparece en la cola o en el historial y debe salir de la lista de llegadas pendientes.
        var agendas = _db.Citas.AsNoTracking()
            .Include(c => c.IdClienteNavigation)
            .Where(c => c.Estado == "Activa" && c.Fecha >= hoy &&
                !_db.Atencions.Any(a => a.IdCita == c.IdCita));
        if (!admin) agendas = agendas.Where(c => c.IdBarbero == u.IdUsuario);

        ViewBag.CitasAgenda = agendas.OrderBy(c => c.Fecha).ThenBy(c => c.Hora)
            .Take(500).ToList();
        ViewBag.EsAdministrador = admin;
        ViewBag.PuedeAgregar = Permiso(u, "Atencion/Agregar");
        ViewBag.PuedeIniciar = Permiso(u, "Atencion/Iniciar");
        ViewBag.PuedeRecibir = Permiso(u, "Atencion/RegistrarDesdeCita");
        ViewBag.PuedeCobrar = Permiso(u, "Pagos/Crear");
        ViewBag.PuedeCancelarIngreso = Permiso(u, "Atencion/Cancelar");
        ViewBag.VerHistorial = Permiso(u, "Atencion/Historial");
        ViewBag.Hoy = hoy;
        ViewBag.HoraActual = TimeOnly.FromDateTime(ahora);
        ViewBag.MiBarberoId = admin ? (int?)null : u.IdUsuario;
        ViewBag.Barberos = admin ? _db.Usuarios.AsNoTracking()
            .Where(b => b.Estado && !b.ContraTemp && b.IdRolNavigation.Estado &&
                b.IdRolNavigation.Nombre == "Barbero")
            .OrderBy(b => b.Nombre).ToList() : new List<Usuario>();
        return View(activos.Concat(historial).ToList());
    }

    // Consulta de disponibilidad para ingreso presencial. Solo muestra horas.
    [HttpGet]
    public IActionResult HorariosOcupados(DateOnly fecha, int? idBarbero)
    {
        var u = Actual();
        if (u == null || !Permiso(u, "Atencion/Agregar")) return SinAcceso(u);
        // Solo el administrador puede consultar el ingreso de otro barbero.
        int id = AgendaBarberoService.EsAdministrador(u) ? (idBarbero ?? 0) : u.IdUsuario;
        var barbero = AgendaBarberoService.BuscarBarbero(_db, id);
        if (barbero == null) return BadRequest(new { error = "Selecciona un barbero valido." });
        var hoy = DateOnly.FromDateTime(AgendaBarberoService.AhoraCostaRica());
        if (fecha != hoy)
            return BadRequest(new { error = "El ingreso presencial solo se registra hoy. Para otra fecha utiliza Citas." });
        if (fecha.DayOfWeek == DayOfWeek.Sunday)
            return Json(new { horasOcupadas = Array.Empty<string>(), horariosPermitidos = Array.Empty<string>(),
                mensaje = "Hoy domingo la barberia esta cerrada. Puedes reservar otro dia desde Citas." });
        // El selector excluye las reservas y los bloqueos del día antes de ofrecer los turnos presenciales.
        var ocupadas = _db.Citas.AsNoTracking().Where(c => c.Fecha == fecha &&
            (c.Estado == "Activa" || c.Estado == "Bloqueada") &&
            (c.IdBarbero == id || (c.IdBarbero == null && c.Barbero == barbero.Nombre)))
            .Select(c => c.Hora).ToList();
        return Json(new
        {
            horasOcupadas = ocupadas.Select(h => h.ToString("HH:mm")).ToList(),
            horariosPermitidos = Enumerable.Range(0, 28)
                .Select(i => new TimeOnly(7, 0).AddMinutes(i * 30))
                .Where(h => AgendaBarberoService.EsHorarioValido(fecha, h, ingresoPresencial: true) &&
                    !ocupadas.Contains(h))
                .Select(h => h.ToString("HH:mm")).ToList()
        });
    }

    // El ingreso sin reserva crea el cliente, la cita y la atención en una misma transacción.
    // La cita reserva el turno también para las consultas de disponibilidad de la web.
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Agregar(string nombre, string? telefono, DateOnly fecha, TimeOnly hora, int? idBarbero)
    {
        var u = Actual();
        if (u == null || !Permiso(u, "Atencion/Agregar")) return SinAcceso(u);
        bool admin = AgendaBarberoService.EsAdministrador(u);
        int barberoId = admin ? idBarbero ?? 0 : u.IdUsuario;
        var barbero = AgendaBarberoService.BuscarBarbero(_db, barberoId);
        var hoy = DateOnly.FromDateTime(AgendaBarberoService.AhoraCostaRica());

        nombre = (nombre ?? "").Trim();
        var telefonoIngresado = (telefono ?? "").Trim();
        telefono = new string(telefonoIngresado.Where(char.IsDigit).ToArray());
        bool telefonoInvalido = telefonoIngresado.Length > 0 &&
            (telefono.Length < 8 || telefono.Length > 15);
        if (nombre.Length is < 2 or > 100 || telefonoInvalido ||
            barbero == null || fecha != hoy || fecha.DayOfWeek == DayOfWeek.Sunday ||
            !AgendaBarberoService.EsHorarioValido(fecha, hora, ingresoPresencial: true))
        {
            TempData["ErrorAtencion"] = "Selecciona un barbero, un cliente y un turno valido de hoy (7:00 a 20:30).";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            // Se vuelve a comprobar la disponibilidad al guardar porque pudo cambiar mientras se llenaba el formulario.
            using var tx = _db.Database.BeginTransaction(IsolationLevel.Serializable);
            if (AgendaBarberoService.Ocupado(_db, barberoId, barbero.Nombre, fecha, hora))
            {
                TempData["ErrorAtencion"] = "Ese horario ya esta reservado para el barbero.";
                return RedirectToAction(nameof(Index));
            }

            // Se crea una ficha independiente para evitar vincular a dos personas que comparten nombre.
            var cliente = new Cliente
            {
                Nombre = nombre,
                Telefono = string.IsNullOrWhiteSpace(telefono) ? "00000000" : telefono,
                FechaRegistro = AgendaBarberoService.AhoraCostaRica()
            };
            // Los guardados intermedios obtienen los ID del cliente y la cita. La transacción confirma los tres registros juntos.
            _db.Clientes.Add(cliente);
            _db.SaveChanges();

            var cita = new Cita
            {
                IdCliente = cliente.IdCliente,
                IdBarbero = barberoId,
                Barbero = barbero.Nombre, // compatibilidad de reportes/vistas antiguos
                Fecha = fecha,
                Hora = hora,
                Estado = "Activa"
            };
            _db.Citas.Add(cita);
            _db.SaveChanges();

            _db.Atencions.Add(new Atencion
            {
                IdCliente = cliente.IdCliente,
                IdBarbero = barberoId,
                IdCita = cita.IdCita,
                Estado = "En espera"
            });
            _db.SaveChanges();
            tx.Commit();
            TempData["ExitoAtencion"] = "Cliente registrado y horario bloqueado en la agenda.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorAtencion"] = "No se pudo reservar ese turno; probablemente otro usuario lo reservo al mismo tiempo.";
        }
        return RedirectToAction(nameof(Index));
    }

    // Un segundo envío para la misma cita debe dejar una sola atención en la cola.
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult RegistrarDesdeCita(int id)
    {
        var u = Actual();
        if (u == null || !Permiso(u, "Atencion/RegistrarDesdeCita")) return SinAcceso(u);
        using var tx = _db.Database.BeginTransaction(IsolationLevel.Serializable);
        var cita = _db.Citas.FirstOrDefault(c => c.IdCita == id);
        if (cita == null) return NotFound();
        if (!AgendaBarberoService.PuedeGestionar(u, cita.IdBarbero)) return StatusCode(403);
        if (cita.Estado != "Activa")
        {
            TempData["ErrorAtencion"] = "La cita no esta activa.";
            return RedirectToAction(nameof(Index));
        }
        // El personal solo puede recibir reservas de la fecha local de hoy, incluso si la agenda muestra días futuros.
        var hoy = DateOnly.FromDateTime(AgendaBarberoService.AhoraCostaRica());
        if (cita.Fecha != hoy)
        {
            TempData["ErrorAtencion"] = "La llegada solo se registra el dia de la cita.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            if (_db.Atencions.Any(a => a.IdCita == id))
            {
                TempData["ExitoAtencion"] = "El cliente ya esta registrado en atencion.";
                return RedirectToAction(nameof(Index));
            }
            _db.Atencions.Add(new Atencion
            {
                IdCliente = cita.IdCliente,
                IdCita = cita.IdCita,
                IdBarbero = cita.IdBarbero,
                Estado = "En espera"
            });
            _db.SaveChanges();
            tx.Commit();
            TempData["ExitoAtencion"] = "Cliente registrado en espera.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorAtencion"] = "Esta cita ya fue recibida o no puede registrarse.";
        }
        return RedirectToAction(nameof(Index));
    }

    // Retirar al cliente cancela también la cita activa y libera el turno.
    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Cancelar(int id)
    {
        var u = Actual();
        if (u == null || !Permiso(u, "Atencion/Cancelar")) return SinAcceso(u);
        using var tx = _db.Database.BeginTransaction(IsolationLevel.Serializable);
        var atencion = _db.Atencions.Include(a => a.IdCitaNavigation)
            .FirstOrDefault(a => a.IdAtencion == id);
        if (atencion == null) return NotFound();
        if (!AgendaBarberoService.PuedeGestionar(u, atencion.IdBarbero)) return StatusCode(403);
        if (atencion.Estado != "En espera")
        {
            TempData["ErrorAtencion"] = "Solo se pueden retirar ingresos en espera.";
            return RedirectToAction(nameof(Index));
        }
        // Un pago registrado impide retirar la atención desde la cola de espera.
        if (_db.Pagos.Any(p => p.IdAtencion == id))
        {
            TempData["ErrorAtencion"] = "Una atencion con pago no puede cancelarse.";
            return RedirectToAction(nameof(Index));
        }
        atencion.Estado = "Cancelado";
        if (atencion.IdCitaNavigation != null && atencion.IdCitaNavigation.Estado == "Activa")
            atencion.IdCitaNavigation.Estado = "Cancelada";
        _db.SaveChanges();
        tx.Commit();
        TempData["ExitoAtencion"] = "Ingreso retirado y turno liberado.";
        return RedirectToAction(nameof(Index));
    }

    // Iniciar cambia el estado de la atención y requiere un envío explícito del formulario.

    [HttpPost, ValidateAntiForgeryToken]
    public IActionResult Iniciar(int id)
    {
        var u = Actual();

        if (u == null || !Permiso(u, "Atencion/Iniciar"))
            return SinAcceso(u);

        using var tx = _db.Database.BeginTransaction(
            IsolationLevel.Serializable);

        var atencion = _db.Atencions
            .Include(a => a.IdCitaNavigation)
            .FirstOrDefault(a => a.IdAtencion == id);

        if (atencion == null)
            return NotFound();

        if (!AgendaBarberoService.PuedeGestionar(
            u, atencion.IdBarbero))
            return StatusCode(403);

        // Solo se admite la transición de espera a servicio.
        if (atencion.Estado != "En espera")
        {
            TempData["ErrorAtencion"] =
                "Esta atencion no se encuentra en espera.";

            return RedirectToAction(nameof(Index));
        }

        var ahora = AgendaBarberoService.AhoraCostaRica();
        var hoy = DateOnly.FromDateTime(ahora);

        // La cita debe seguir activa y corresponder a hoy. Se permite adelantar el inicio
        // si el barbero ya está disponible.
        if (atencion.IdCitaNavigation != null)
        {
            var cita = atencion.IdCitaNavigation;

            if (cita.Estado != "Activa")
            {
                TempData["ErrorAtencion"] =
                    "La cita no se encuentra activa.";

                return RedirectToAction(nameof(Index));
            }

            if (cita.Fecha != hoy)
            {
                TempData["ErrorAtencion"] =
                    "Solo puedes iniciar citas del dia de hoy.";

                return RedirectToAction(nameof(Index));
            }
        }

        try
        {
            // Un barbero puede tener varias llegadas en espera, pero solo un servicio en curso.
            if (atencion.IdBarbero.HasValue &&
                _db.Atencions.Any(a =>
                    a.IdBarbero == atencion.IdBarbero &&
                    a.IdAtencion != atencion.IdAtencion &&
                    a.Estado == "En servicio"))
            {
                TempData["ErrorAtencion"] =
                    "El barbero ya tiene una atencion en servicio.";

                return RedirectToAction(nameof(Index));
            }

            // La hora de inicio refleja el comienzo real del servicio.
            atencion.Estado = "En servicio";
            atencion.HoraInicio = TimeOnly.FromDateTime(ahora);

            _db.SaveChanges();
            tx.Commit();

            TempData["ExitoAtencion"] =
                "Atencion iniciada correctamente.";
        }
        catch (DbUpdateException)
        {
            TempData["ErrorAtencion"] =
                "No se pudo iniciar la atencion. Intenta nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }


    // Esta ruta abre el cobro. La atención se finaliza cuando se confirma el pago.
    [HttpGet]
    public IActionResult Finalizar(int id)
    {
        var u = Actual();
        if (u == null || !Permiso(u, "Pagos/Crear")) return SinAcceso(u);
        var atencion = _db.Atencions.AsNoTracking().FirstOrDefault(a => a.IdAtencion == id);
        if (atencion == null) return NotFound();
        if (!AgendaBarberoService.PuedeGestionar(u, atencion.IdBarbero)) return StatusCode(403);
        if (atencion.Estado != "En servicio")
        {
            TempData["ErrorAtencion"] = "La atencion no esta en servicio.";
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction("Registrar", "Pagos", new { idAtencion = id });
    }
}
